#include "ialas_internal.hpp"
#include <cmath>
#include <cstring>
#include <new>

namespace ialas {

static float prandtl(int b, float gap, float omega, float vi, float R)
{
	float g = std::max(gap, 0.001f);
	float f = 0.5f * b * g / std::max(std::fabs(vi) / std::max(omega * R, 1.f) + 0.03f, 0.02f);
	float F = (2.f / Pi) * std::acos(clampf(std::exp(-f), -1.f, 1.f));
	return F < 0.15f ? 0.15f : F;
}

static float ground_effect(float R, float z)
{
	float h = std::max(z, 0.15f * R);
	float t = R / (4.f * h);
	float den = 1.f - t * t;
	if (den < 0.72f) den = 0.72f;
	float ge = 1.f / den;
	return ge > 1.4f ? 1.4f : ge;
}

void bemt_step(
	int blades, float R, float r0, float omega, int dirI,
	float col, float cycP, float cycR, float colTravel, float cycTravel, float washout,
	float liftNumber, float stall, float drag0, float dragExp,
	float vx, float vy, float vz, float rho, float aSound, float alt, float dt,
	float* Fx, float* Fy, float* Fz, float* Tx, float* Ty, float* Tz,
	float* thrust, float* mu, float* vrs,
	float* vi, float* viAero, float* viLong, float* viLat, float* alphaLag)
{
	*Fx = *Fy = *Fz = *Tx = *Ty = *Tz = 0.f;
	*thrust = *mu = *vrs = 0.f;
	if (std::fabs(omega) < 0.5f) return;
	int nR = 12, nA = 12;
	if (blades < 2) blades = 2;
	R = std::max(R, 1.f);
	r0 = clampf(r0, 0.05f * R, 0.35f * R);
	float dir = dirI >= 0 ? 1.f : -1.f;
	float area = Pi * R * R;
	float sigma = clampf(rho / Rho0, 0.08f, 2.f);
	float strip = 3.f / (float)nR;
	float vh = std::sqrt(vx * vx + vy * vy);
	float vTip = std::fabs(omega) * R;
	*mu = vh / std::max(vTip, 1.f);
	float theta0 = col * colTravel;
	float a1 = cycP * cycTravel;
	float b1 = cycR * cycTravel;
	float ge = ground_effect(R, std::max(alt, 0.2f));
	float descent = -vz;
	float vrsV = 0.f;
	if (descent > 0.5f)
		vrsV = clampf((descent - 0.4f * std::max(*vi, 1.f)) / 4.f, 0.f, 1.f) * clampf(1.f - vh / 12.f, 0.f, 1.f);
	*vrs = vrsV;
	float clA = std::max(liftNumber, 0.0001f);
	stall = std::max(stall, 6.f);
	float forceX = 0, forceY = 0, forceZ = 0;
	float tqX = 0, tqY = 0, tqZ = 0;
	float th = 0;
	float dr = (R - r0) / nR;
	float dpsi = (Pi * 2.f) / nA;
	for (int ia = 0; ia < nA; ++ia)
	{
		float psi = ia * dpsi;
		float cpsi = std::cos(psi), spsi = std::sin(psi);
		float viPsi = (*viAero) * (1.f + (*viLong) * 0.35f * cpsi + (*viLat) * 0.35f * spsi);
		viPsi *= (1.f - 0.35f * vrsV);
		for (int ir = 0; ir < nR; ++ir)
		{
			float r = r0 + (ir + 0.5f) * dr;
			float x = r / R;
			float Fpr = prandtl(blades, 1.f - x, std::fabs(omega), viPsi, R);
			float ut = dir * omega * r + vx * spsi - vy * cpsi;
			float upVel = vz - viPsi;
			float u = std::sqrt(ut * ut + upVel * upVel);
			if (u < 1.f) continue;
			float thetaDeg = theta0 - washout * (1.f - x) + a1 * cpsi + b1 * spsi;
			float phiDeg = std::atan2(upVel, ut) * Rad2Deg;
			if (ut < 0.f)
			{
				phiDeg = std::atan2(upVel, -ut) * Rad2Deg;
				thetaDeg = -thetaDeg;
			}
			float alphaDeg = thetaDeg - phiDeg;
			*alphaLag = lerp(*alphaLag, alphaDeg, 1.f - std::exp(-dt / 0.035f));
			float alphaUse = alphaDeg;
			if (std::fabs(alphaDeg) > stall * 0.65f)
				alphaUse = lerp(*alphaLag, alphaDeg, 0.35f);
			float absA = std::fabs(alphaUse);
			float mach = u / std::max(aSound, 50.f);
			float betaC = mach < 0.92f ? 1.f / std::sqrt(std::max(1.f - mach * mach, 0.12f)) : 2.4f;
			float cl = clA * alphaUse * betaC;
			if (absA > stall)
			{
				float over = (absA - stall) * 0.1f;
				float stalled = 2.f * std::sin(alphaUse * Deg2Rad) * clA * stall;
				float t = clampf(over, 0.f, 1.f);
				t = t * t * (3.f - 2.f * t);
				cl = lerp(cl, stalled, t);
			}
			float cd = drag0 + dragExp * (1.f - std::cos(2.f * alphaUse * Deg2Rad));
			if (mach > 0.85f) cd += (mach - 0.85f) * 0.08f;
			if (ut < 0.f) cd *= 1.35f;
			float qSigma = sigma * u * u;
			float dL = cl * qSigma * strip * Fpr * ge;
			float dD = cd * qSigma * strip;
			/* disk: x fwd, y right, z up. tHat in disk plane. */
			float tHx = spsi * dir, tHy = cpsi * dir;
			float tHlen = std::sqrt(tHx * tHx + tHy * tHy);
			if (tHlen < 1e-6f) { tHx = 0; tHy = 1; tHlen = 1; }
			tHx /= tHlen; tHy /= tHlen;
			/* pHat = tHat × diskN, diskN = z */
			float pHx = tHy, pHy = -tHx, pHz = 0.f;
			float sgn = ut == 0.f ? 1.f : signf(ut);
			float dFx = pHx * dL - tHx * dD * sgn;
			float dFy = pHy * dL - tHy * dD * sgn;
			float dFz = pHz * dL;
			float scaleB = blades / (float)nA;
			dFx *= scaleB; dFy *= scaleB; dFz *= scaleB;
			forceX += dFx; forceY += dFy; forceZ += dFz;
			float armx = r * spsi, army = r * cpsi;
			/* torque = arm × dF, arm = (armx, army, 0) wait: right*cpsi + fwd*spsi */
			float ax = r * spsi, ay = r * cpsi;
			tqX += ay * dFz;
			tqY += -ax * dFz;
			tqZ += ax * dFy - ay * dFx;
			th += dFz;
		}
	}
	*Fx = forceX; *Fy = forceY; *Fz = forceZ;
	*Tx = tqX; *Ty = tqY; *Tz = tqZ;
	*thrust = th;
	float v = std::sqrt(vh * vh + (vz - *vi) * (vz - *vi));
	float mdot = 2.f * std::max(rho, 0.15f) * area * std::max(v, 0.5f);
	float viEq = mdot > 1.f ? th / mdot : 0.f;
	float tau = 0.18f;
	*vi = lerp(*vi, viEq, 1.f - std::exp(-dt / tau));
	float dd = th * 0.04f / std::max(area * (1.f + vh * 0.1f), 1.f);
	*viAero = lerp(*viAero, dd, 1.f - std::exp(-dt / 0.12f));
	float mu = std::max(*mu, 0.05f);
	float kx = clampf(15.f * mu / (mu + std::fabs(*vi) / std::max(vTip, 1.f) + 0.1f), 0.f, 1.6f);
	*viLong = lerp(*viLong, kx, 1.f - std::exp(-dt / tau));
	float h = std::sqrt(vx * vx + vy * vy);
	float ky = h < 0.2f ? 0.f : vy / h;
	*viLat = lerp(*viLat, 0.4f * ky * mu, 1.f - std::exp(-dt / tau));
}

} // namespace ialas

struct IalasRotor
{
	int blades, dir;
	float R, hub, rpm, lift, colT, cycT, wash;
	float vi, viAero, viLong, viLat, alphaLag;
};

IalasRotor* ialas_rotor_create(int blades, float radius, float hub,
	float rpm, int direction, float lift_number,
	float col_travel, float cyc_travel, float washout)
{
	IalasRotor* r = new (std::nothrow) IalasRotor();
	if (!r) return nullptr;
	r->blades = blades; r->dir = direction;
	r->R = radius; r->hub = hub; r->rpm = rpm;
	r->lift = lift_number; r->colT = col_travel; r->cycT = cyc_travel; r->wash = washout;
	r->vi = r->viAero = r->viLong = r->viLat = r->alphaLag = 0.f;
	return r;
}

void ialas_rotor_destroy(IalasRotor* r) { delete r; }

void ialas_rotor_step(IalasRotor* r, const IalasRotorIn* in, IalasRotorOut* out)
{
	using namespace ialas;
	std::memset(out, 0, sizeof(*out));
	if (!r || !in) return;
	AirState air;
	isa_sample(in->alt_m, &air);
	float omega = r->rpm * (Pi * 2.f) / 60.f;
	float dt = in->dt > 0.001f ? in->dt : 0.02f;
	bemt_step(r->blades, r->R, r->hub, omega, r->dir,
		in->collective, in->cyclic_p, in->cyclic_r, r->colT, r->cycT, r->wash,
		r->lift, 12.f, 0.00012f, 0.0012f,
		in->vx, in->vy, in->vz, air.rho, air.a, in->alt_m, dt,
		&out->Fx, &out->Fy, &out->Fz, &out->Tx, &out->Ty, &out->Tz,
		&out->thrust, &out->mu, &out->vrs,
		&r->vi, &r->viAero, &r->viLong, &r->viLat, &r->alphaLag);
}
