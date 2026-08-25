#pragma once
#include <ialas/ialas.h>
#include <cmath>
#include <string>
#include <vector>

namespace ialas {

const float Pi = 3.14159265f;
const float Deg2Rad = Pi / 180.f;
const float Rad2Deg = 180.f / Pi;
const float Rho0 = 1.225f;

inline float clampf(float x, float a, float b)
{
	return x < a ? a : (x > b ? b : x);
}
inline float lerp(float a, float b, float t) { return a + (b - a) * t; }
inline float signf(float x) { return x < 0.f ? -1.f : 1.f; }

enum class AnalogId { T38, A10, B1, G39, Su27, Ov10, B2, F35b, Av8b, E2, V22 };
enum class AirframeKind { Jet, Prop, Gripen, Flanker, Aew, Wing, Warthog, Stovl, Bone };

struct AnalogSpec
{
	char code[8];
	float Sref, AR, Vh, Oswald, StallDeg, AlphaLim, FadeStart;
	float CLa, CL0, CD0, Cma, Cm0, CYb, Clb, Cnb;
	float CLq, Cmq, ClpStd, Clr, Cnp, Cnr, CYp, CYr;
	float Cmde, CLde, Clda, Cndr, CYdr;
	float CLflap, CDflap, Cmflap, CDsb, CLsb, Cmsb;
	float CDgear, CLgear, Cmgear, CDduct, Mdd, CLmax;
};

struct AnalogCoeff { float CL, CD, CY, Cl, Cm, Cn; };

struct AnalogBook
{
	std::string code;
	float Sref, AR, Vh, StallDeg, AlphaLim, FadeStart;
	float Cla, CL0, Cma, CD0, CLq, Cmq, ClpIalas, Clr, Cnp, Cnr, CYp, CYr;
	float Cmde, CLde, Clda, Cndr, CYdr;
	float CLflap, CDflap, Cmflap, CDsb, CLsb, Cmsb;
	float CDgear, CLgear, Cmgear, CDduct, Mdd;
	AnalogBook* swept = nullptr;
	std::vector<float> CL, CD, CY, Cl, Cm, Cn;

	static AnalogBook bake(const AnalogSpec& s);
	bool lookup(float aRad, float bRad, float mach, AnalogCoeff* o) const;
	bool lookupSweep(float aRad, float bRad, float mach, float sweep, AnalogCoeff* o) const;
	float polarCL(float aDeg, float mach) const;
	float lerpDer(float sweep, bool mq) const;
	float lerpCD0(float sweep) const;
	float lerpStall(float sweep) const;
};

AnalogId parse_analog(const char* s);
AirframeKind parse_kind(const char* s);
const AnalogBook* book_of(AnalogId id);
const char* analog_code(AnalogId id);
bool uses_hover(AirframeKind k);

struct AirState
{
	float alt, T, P, rho, a, sigma;
};

void isa_sample(float alt_m, AirState* air);

void buildup(
	const AnalogBook& book,
	float aUse, float beta, float mach, float aDeg, bool stalled,
	float phat, float qhat, float rhat, float ahat,
	float de, float da, float dr, float dg, float sb,
	float sweep, float flap, float duct, float ralt, float span, float clShift,
	float* CL, float* CD, float* CY, float* Cl, float* Cm, float* Cn);

void plant_tune(
	AirframeKind kind, float aDeg, bool stalled,
	float de, float da, float tas, float power, float duct,
	float* CL, float* CD, float* Cl, float* Cm, float* Cn);

void extra_torque(
	AirframeKind kind,
	float p, float qRate, float r, float hover,
	float Ixx, float Iyy, float Izz, float length, float span, float V,
	float thrust, float stickP, float stickR, float stickY, float power, float aDeg,
	float* Tx, float* Ty, float* Tz);

void fcs_law(
	AirframeKind kind, float V, float ralt, int gear, int wow,
	float hover, float aDeg, float bDeg, float power,
	float wx, float wy, float wz,
	float stickP, float stickR, float stickY, float dt,
	float* de, float* da, float* dr);

void bemt_step(
	int blades, float R, float r0, float omega, int dir,
	float col, float cycP, float cycR, float colTravel, float cycTravel, float washout,
	float liftNumber, float stall, float drag0, float dragExp,
	float vx, float vy, float vz, float rho, float aSound, float alt, float dt,
	float* Fx, float* Fy, float* Fz, float* Tx, float* Ty, float* Tz,
	float* thrust, float* mu, float* vrs,
	float* vi, float* viAero, float* viLong, float* viLat, float* alphaLag);

} // namespace ialas
