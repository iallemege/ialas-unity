#include "ialas_internal.hpp"
#include <algorithm>
#include <cmath>
#include <cstring>
#include <new>

namespace ialas {

void isa_sample(float alt_m, AirState* air)
{
	const float T0 = 288.15f, P0 = 101325.f, L = 0.0065f, G0 = 9.80665f, R = 287.05287f, Gamma = 1.4f, Tropo = 11000.f;
	float h = clampf(alt_m, -500.f, 20000.f);
	float t, p;
	if (h <= Tropo)
	{
		t = T0 - L * h;
		if (t < 180.f) t = 180.f;
		p = P0 * std::pow(t / T0, G0 / (R * L));
	}
	else
	{
		t = 216.65f;
		float tTrop = T0 - L * Tropo;
		float pTrop = P0 * std::pow(tTrop / T0, G0 / (R * L));
		p = pTrop * std::exp(-G0 * (h - Tropo) / (R * std::max(t, 180.f)));
	}
	air->alt = h;
	air->T = t;
	air->P = p;
	air->rho = p / (R * std::max(t, 180.f));
	air->a = std::sqrt(Gamma * R * std::max(t, 180.f));
	air->sigma = air->rho / Rho0;
}

void buildup(
	const AnalogBook& book,
	float aUse, float beta, float mach, float aDeg, bool stalled,
	float phat, float qhat, float rhat, float ahat,
	float de, float da, float dr, float dg, float sb,
	float sweep, float flap, float duct, float ralt, float span, float clShift,
	float* CL, float* CD, float* CY, float* Cl, float* Cm, float* Cn)
{
	AnalogCoeff cell;
	if (!book.lookupSweep(aUse, beta, mach, sweep, &cell))
	{
		*CL = 0.4f; *CD = 0.04f; *CY = -0.38f * beta;
		*Cl = -0.07f * beta; *Cm = -0.10f * aUse; *Cn = 0.08f * beta;
		return;
	}
	*CL = cell.CL + clShift;
	*CD = cell.CD;
	*CY = cell.CY;
	*Cl = cell.Cl;
	*Cm = cell.Cm;
	*Cn = cell.Cn;
	float CLq = book.CLq;
	float Cmq = book.lerpDer(sweep, true);
	if (book.swept && sweep > 0.02f)
		CLq = lerp(book.CLq, book.swept->CLq, clampf(sweep, 0.f, 1.f));
	float Clp = book.ClpIalas;
	float Cnr = book.Cnr;
	if (book.swept && sweep > 0.02f)
	{
		float t = clampf(sweep, 0.f, 1.f);
		Clp = lerp(book.ClpIalas, book.swept->ClpIalas, t);
		Cnr = lerp(book.Cnr, book.swept->Cnr, t);
	}
	*CL += CLq * qhat + 0.35f * CLq * ahat;
	*Cm += Cmq * qhat + 0.42f * Cmq * ahat;
	*Cl += Clp * phat + book.Clr * rhat;
	*Cn += book.Cnp * phat + Cnr * rhat;
	*CY += book.CYp * phat + book.CYr * rhat;

	float deEff = 1.f, daEff = 1.f;
	float mdd = book.Mdd;
	if (book.swept && sweep > 0.02f)
		mdd = lerp(book.Mdd, book.swept->Mdd, clampf(sweep, 0.f, 1.f));
	if (mach > 0.86f)
	{
		float tm = mach - 0.86f;
		deEff = clampf(1.f - 0.70f * tm, 0.35f, 1.f);
		daEff = clampf(1.f - 0.40f * tm, 0.50f, 1.f);
	}
	if (mach > mdd)
		*CD += 0.55f * (mach - mdd) * (mach - mdd);

	float fl = clampf(flap, 0.f, 1.f);
	*CL += book.CLflap * fl;
	*CD += book.CDflap * fl;
	*Cm += book.Cmflap * fl;
	*CD += book.CDduct * clampf(duct, 0.f, 1.f);
	*CL += book.CLde * de * deEff + book.CLgear * dg + book.CLsb * sb;
	*CD += 0.010f * std::fabs(de) + 0.008f * std::fabs(da) + book.CDgear * dg + book.CDsb * sb;
	*CY += book.CYdr * dr;
	*Cm += book.Cmde * de * deEff + book.Cmgear * dg + book.Cmsb * sb;
	*Cm = clampf(*Cm, -0.36f, 0.36f);
	if (ralt < 1.15f && dg > 0.35f)
	{
		*Cl *= 0.22f; *Cn *= 0.22f; *CY *= 0.22f;
	}
	*Cl += book.Clda * da * daEff + 0.030f * dr;
	*Cn += book.Cndr * dr + -0.040f * da * daEff;
	if (stalled)
	{
		*Cm -= 0.08f * signf(aUse);
		*Cl += 0.05f * signf(beta + 0.015f * da);
		*CD += 0.08f;
		*CL *= 0.94f;
	}
}

void plant_tune(
	AirframeKind kind, float aDeg, bool stalled,
	float de, float da, float tas, float power, float duct,
	float* CL, float* CD, float* Cl, float* Cm, float* Cn)
{
	if (kind == AirframeKind::Prop)
	{
		float wash = clampf(power, 0.f, 1.f) * clampf((42.f - tas) / 36.f, 0.f, 1.f);
		*CL += 0.22f * wash;
		*CD += 0.035f * wash;
		*Cm += 0.06f * de * wash;
		*Cn += -0.045f * power * (aDeg * Deg2Rad);
		if (aDeg > 12.f) *CD += 0.04f * (aDeg - 12.f) / 10.f;
	}
	else if (kind == AirframeKind::Gripen || kind == AirframeKind::Flanker)
	{
		float a0 = kind == AirframeKind::Gripen ? 7.f : 6.f;
		float aPeak = kind == AirframeKind::Gripen ? 26.f : 24.f;
		float clAdd = kind == AirframeKind::Gripen ? 0.38f : 0.44f;
		float vortex = 0.f;
		if (aDeg > a0 && aDeg < aPeak + 4.f)
			vortex = clampf((aDeg - a0) / 11.f, 0.f, 1.f) * (1.f - clampf((aDeg - aPeak) / 6.f, 0.f, 1.f));
		*CL += clAdd * vortex;
		*CD += 0.030f * vortex;
		*Cm += (kind == AirframeKind::Gripen ? 0.04f : 0.03f) * vortex;
		if (kind == AirframeKind::Gripen) *Cl += 0.10f * da;
		if (stalled) *CL *= 0.90f;
	}
	else if (kind == AirframeKind::Aew)
		*CD += 0.050f * clampf(duct, 0.f, 1.f);
	else if (kind == AirframeKind::Stovl)
		*CD += 0.020f * clampf(duct, 0.f, 1.f);
}

void extra_torque(
	AirframeKind kind,
	float p, float qRate, float r, float hover,
	float Ixx, float Iyy, float Izz, float length, float span, float V,
	float thrust, float stickP, float stickR, float stickY, float power, float aDeg,
	float* Tx, float* Ty, float* Tz)
{
	*Tx = *Ty = *Tz = 0.f;
	auto add_roll = [&](float k) { *Tz += Ixx * (-k * p); };
	if (kind == AirframeKind::Prop)
	{
		add_roll(1.6f);
		*Ty += Izz * (-0.22f * power * (0.4f + std::fabs(aDeg) * 0.03f));
	}
	if (kind == AirframeKind::Jet) add_roll(1.8f);
	if (kind == AirframeKind::Bone) add_roll(1.4f);
	if (kind == AirframeKind::Gripen)
	{
		if (thrust > 200.f)
		{
			float fade = 1.f - clampf((V - 240.f) / 90.f, 0.f, 1.f);
			float lever = std::max(0.32f * length, 2.4f);
			if (Ixx < 400.f) Ixx = 400.f;
			if (Iyy < 400.f) Iyy = 400.f;
			if (Izz < 400.f) Izz = 400.f;
			*Tx += (-thrust * stickP * 0.24f * lever) * fade;
			*Ty += (thrust * stickY * 0.20f * lever) * fade;
			*Tz += (-thrust * stickR * 0.14f * 0.16f * span) * fade;
		}
		add_roll(0.55f);
	}
	if (kind == AirframeKind::Flanker) add_roll(1.2f);
	if (kind == AirframeKind::Warthog) add_roll(2.0f);
	if (kind == AirframeKind::Wing)
	{
		*Ty += Izz * (-1.6f * r);
		add_roll(1.2f);
	}
	if (uses_hover(kind) && hover > 0.20f && V > 10.f)
	{
		float damp = kind == AirframeKind::Aew ? 1.4f : 1.2f;
		*Tx += Iyy * (-qRate * damp * hover);
		*Ty += Izz * (-r * damp * hover);
		*Tz += Ixx * (-p * damp * hover);
	}
}

static float follow(float cur, float cmd, float dt, float rate)
{
	float maxd = rate * dt;
	float stepped = cur + clampf(cmd - cur, -maxd, maxd);
	float a = 1.f - std::exp(-dt / 0.035f);
	return stepped + (cmd - stepped) * a;
}

void fcs_law(
	AirframeKind kind, float V, float ralt, int gear, int wow,
	float hover, float aDeg, float bDeg, float power,
	float wx, float wy, float wz,
	float stickP, float stickR, float stickY, float dt,
	float* de, float* da, float* dr)
{
	float rawP = clampf(stickP, -1.f, 1.f);
	float rawR = clampf(stickR, -1.f, 1.f);
	float rawY = clampf(stickY, -1.f, 1.f);
	float qAero = -wx;
	float rollRate = -wz;
	bool onPad = ralt < 3.2f && (gear || wow);
	if (onPad)
	{
		*de = rawP; *da = rawR; *dr = rawY;
		if (V > 62.f && rawP > -0.08f) *de = std::max(*de, 0.16f);
	}
	else
	{
		float spd = clampf((V - 50.f) / 180.f, 0.f, 1.f);
		float qMax = lerp(0.72f, 0.36f, spd);
		float pMax = lerp(2.2f, 1.40f, spd);
		float rMax = lerp(0.55f, 0.32f, spd);
		if (kind == AirframeKind::Gripen)
		{
			qMax = lerp(0.85f, 0.40f, spd);
			pMax = lerp(3.6f, 2.40f, spd);
		}
		float qTgt = rawP * qMax;
		float aLim = book_of(AnalogId::T38)->AlphaLim;
		const AnalogBook* bk = book_of(
			kind == AirframeKind::Gripen ? AnalogId::G39 :
			kind == AirframeKind::Flanker ? AnalogId::Su27 :
			kind == AirframeKind::Warthog ? AnalogId::A10 : AnalogId::T38);
		aLim = bk->AlphaLim;
		if (aDeg > aLim && qTgt > 0.f)
			qTgt *= 1.f - 0.35f * clampf((aDeg - aLim) / 10.f, 0.f, 1.f);
		*de = rawP * 0.96f + clampf(-0.28f * (qAero - qTgt), -0.12f, 0.12f);
		*da = rawR * 0.94f + clampf(-0.32f * (rollRate - rawR * pMax), -0.14f, 0.14f);
		*dr = rawY * 0.92f + clampf(-0.28f * (wy - rawY * rMax), -0.12f, 0.12f);
		if (std::fabs(rawY) <= 0.12f)
			*dr += clampf(0.014f * bDeg, -0.12f, 0.12f);
		if (kind == AirframeKind::Prop && power > 0.35f && std::fabs(rawY) <= 0.12f)
			*dr += -0.06f * power;
		(void)hover;
	}
	*de = clampf(*de, -1.f, 1.f);
	*da = clampf(*da, -1.f, 1.f);
	*dr = clampf(*dr, -1.f, 1.f);
	(void)dt; (void)power;
}

struct FixedState
{
	AnalogId analog;
	AirframeKind kind;
	float S, span, length, c;
	float mass, Ixx, Iyy, Izz, maxThrust;
	float aLag, aPrev;
	int haveAPrev, stalled, airborne;
	float de, da, dr, dg, sb;
};

} // namespace ialas

struct IalasFixed { ialas::FixedState s; };

IalasFixed* ialas_fixed_create(const char* analog, const char* kind,
	float S, float span, float length,
	float mass, float Ixx, float Iyy, float Izz,
	float max_thrust)
{
	IalasFixed* p = new (std::nothrow) IalasFixed();
	if (!p) return nullptr;
	std::memset(&p->s, 0, sizeof(p->s));
	p->s.analog = ialas::parse_analog(analog);
	p->s.kind = ialas::parse_kind(kind);
	p->s.S = S > 4.f ? S : 16.f;
	p->s.span = span > 2.f ? span : 8.f;
	p->s.length = length > 4.f ? length : 12.f;
	p->s.c = p->s.S / p->s.span;
	p->s.mass = mass > 50.f ? mass : 400.f;
	p->s.Ixx = Ixx > 50.f ? Ixx : 200.f;
	p->s.Iyy = Iyy > 50.f ? Iyy : 200.f;
	p->s.Izz = Izz > 50.f ? Izz : 200.f;
	p->s.maxThrust = max_thrust;
	return p;
}

void ialas_fixed_destroy(IalasFixed* p) { delete p; }

void ialas_fixed_step(IalasFixed* p, const IalasFixedIn* in, IalasFixedOut* out)
{
	using namespace ialas;
	std::memset(out, 0, sizeof(*out));
	if (!p || !in) return;
	FixedState& s = p->s;
	const AnalogBook* book = book_of(s.analog);
	AirState air;
	isa_sample(in->alt_m, &air);
	float rho = air.rho > 0.2f ? air.rho : 1.225f;
	float V = std::sqrt(in->u * in->u + in->v * in->v + in->w * in->w);
	float u = in->u, vlat = in->v, w = in->w;
	/* IALAS: u along +Z fwd is `w` of this struct? API: u,v,w = body vel about X,Y,Z
	   X right, Y up, Z fwd ⇒ aero u_fwd = w, v_right = u, w_up = v */
	float u_fwd = in->w;
	float v_right = in->u;
	float w_up = in->v;
	float Vsafe = std::max(V, 1.f);
	float alpha = std::atan2(-w_up, std::max(u_fwd, 4.f));
	float beta = std::asin(clampf(v_right / Vsafe, -0.95f, 0.95f));
	if (uses_hover(s.kind) && V < 22.f)
	{
		float aw = clampf((V - 8.f) / 14.f, 0.f, 1.f);
		alpha *= aw; beta *= aw;
	}
	float mach = V / (air.a > 50.f ? air.a : 340.f);
	float dt = in->dt > 0.001f ? in->dt : 0.02f;
	float tau = clampf(1.4f * s.c / (2.f * std::max(V, 8.f)), 0.03f, 0.10f);
	s.aLag = lerp(s.aLag, alpha, 1.f - std::exp(-dt / tau));
	float adot = 0.f;
	if (s.haveAPrev) adot = clampf((alpha - s.aPrev) / dt, -1.2f, 1.2f);
	s.aPrev = alpha; s.haveAPrev = 1;
	float aDeg = alpha * Rad2Deg;
	float stall = book->lerpStall(in->sweep);
	if (!(uses_hover(s.kind) && (in->duct > 0.45f || V < 40.f)))
	{
		if (!s.stalled && std::fabs(aDeg) > stall) s.stalled = 1;
		if (s.stalled && std::fabs(aDeg) < stall - 3.2f) s.stalled = 0;
	}
	else s.stalled = 0;

	float hover = 0.f, wingMix = 1.f;
	if (uses_hover(s.kind))
	{
		hover = clampf(in->duct, 0.f, 1.f);
		wingMix = (1.f - hover) * clampf((V - 28.f) / 55.f, 0.f, 1.f);
	}

	float de, da, dr;
	fcs_law(s.kind, V, in->alt_m, in->gear, in->wow, hover, aDeg, beta * Rad2Deg, in->throttle,
		in->wx, in->wy, in->wz, in->stick_p, in->stick_r, in->stick_y, dt, &de, &da, &dr);
	s.de = follow(s.de, de, dt, 8.5f);
	s.da = follow(s.da, da, dt, 8.5f);
	s.dr = follow(s.dr, dr, dt, 8.5f);
	s.dg = follow(s.dg, in->gear ? 1.f : 0.f, dt, 1.6f);
	s.sb = follow(s.sb, clampf(in->brake, 0.f, 1.f), dt, 1.6f);

	float p_ialas = in->wz;
	float qRate = in->wx;
	float r_ialas = in->wy;
	float Vrate = V;
	if (uses_hover(s.kind) && Vrate < 22.f) Vrate = 22.f;
	if (Vrate < 8.f) Vrate = 8.f;
	float phat = p_ialas * s.span / (2.f * Vrate);
	float qhat = -qRate * s.c / (2.f * Vrate);
	float rhat = r_ialas * s.span / (2.f * Vrate);
	float ahat = adot * s.c / (2.f * Vrate);

	float qto = 0.5f * rho * 70.f * 70.f;
	float need = (s.mass * 9.81f) / (qto * s.S) * 1.12f;
	need = clampf(need, 0.34f, 1.28f);
	if (s.kind == AirframeKind::Gripen && need > 0.55f) need = 0.55f;
	float clGear = book->polarCL(-3.f, 0.20f);
	float clShift = clampf(need - clGear, 0.f, 0.45f);

	float CL, CD, CY, Clat, Cm, Cn;
	buildup(*book, s.aLag, beta, mach, aDeg, s.stalled != 0,
		phat, qhat, rhat, ahat, s.de, s.da, s.dr, s.dg, s.sb,
		in->sweep, in->flap, in->duct, in->alt_m, s.span, clShift,
		&CL, &CD, &CY, &Clat, &Cm, &Cn);
	plant_tune(s.kind, aDeg, s.stalled != 0, s.de, s.da, V, in->throttle, in->duct,
		&CL, &CD, &Clat, &Cm, &Cn);

	float fadeStart = book->FadeStart;
	if (std::fabs(aDeg) > fadeStart && !uses_hover(s.kind))
	{
		float fade = 1.f - clampf((std::fabs(aDeg) - fadeStart) / 12.f, 0.f, 1.f);
		if (fade < 0.12f) fade = 0.12f;
		CL *= fade;
	}
	if (!uses_hover(s.kind) && std::fabs(aDeg) > book->StallDeg)
	{
		float dump = 1.f - clampf((std::fabs(aDeg) - book->StallDeg) / 10.f, 0.f, 1.f);
		if (dump < 0.10f) dump = 0.10f;
		CL *= dump;
		Cm -= 0.04f * signf(aDeg);
	}

	float qbar = 0.5f * rho * V * V;
	float L = qbar * s.S * CL;
	float D = qbar * s.S * CD;
	float Y = qbar * s.S * CY;
	if (uses_hover(s.kind))
	{
		L *= wingMix; Y *= wingMix;
		D += 0.5f * rho * V * V * s.S * 0.20f * hover;
	}

	/* IALAS body: X right, Y up, Z fwd. Lift ⟂ V in the pitch plane, drag along -V. */
	float ca = std::cos(alpha), sa = std::sin(alpha);
	float cb = std::cos(beta), sb = std::sin(beta);
	float Fx = Y - D * sb;
	float Fy = L * ca + D * sa * cb;
	float Fz = L * sa - D * ca * cb;

	float Lm = qbar * s.S * s.span * Clat;
	float Mm = qbar * s.S * s.c * Cm;
	float Nm = qbar * s.S * s.span * Cn;
	if (uses_hover(s.kind))
	{
		Lm *= wingMix; Nm *= wingMix;
		Mm *= lerp(0.35f, 1.f, wingMix);
	}

	/* IALAS: Tx about right (pitch), Ty about up (yaw), Tz about fwd (roll)
	   angAcc = right*(-Mm/Iyy) + up*(Nm/Izz) + fwd*(-Lm/Ixx)
	   torque = I * alpha ⇒ Tx = -Mm, Ty = Nm, Tz = -Lm */
	float Tx = -Mm;
	float Ty = Nm;
	float Tz = -Lm;
	float eTx, eTy, eTz;
	float thrust = clampf(in->throttle, 0.f, 1.f) * s.maxThrust;
	extra_torque(s.kind, p_ialas, qRate, r_ialas, hover,
		s.Ixx, s.Iyy, s.Izz, s.length, s.span, V,
		thrust, in->stick_p, in->stick_r, in->stick_y, in->throttle, aDeg,
		&eTx, &eTy, &eTz);
	Tx += eTx; Ty += eTy; Tz += eTz;
	Fz += thrust;

	out->Fx = Fx; out->Fy = Fy; out->Fz = Fz;
	out->Tx = Tx; out->Ty = Ty; out->Tz = Tz;
	out->CL = CL; out->CD = CD;
	out->alpha_deg = aDeg; out->beta_deg = beta * Rad2Deg;
	std::strncpy(out->src, analog_code(s.analog), 15);
	out->src[15] = 0;
	(void)u; (void)vlat; (void)w;
}
