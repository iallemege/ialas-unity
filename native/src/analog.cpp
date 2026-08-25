#include "ialas_internal.hpp"
#include <algorithm>
#include <cmath>
#include <cstring>
#include <vector>

namespace ialas {

static const float kA[] = { -8.f, -4.f, 0.f, 4.f, 8.f, 12.f, 16.f, 20.f, 24.f, 28.f, 32.f, 36.f };
static const float kB[] = { -16.f, -8.f, 0.f, 8.f, 16.f };
static const float kM[] = { 0.20f, 0.45f, 0.70f, 0.90f, 1.15f, 1.40f };
static const int kNa = 12, kNb = 5, kNm = 6;

static int ix(int ia, int ib, int im)
{
	if (ia < 0) ia = 0;
	if (ib < 0) ib = 0;
	if (im < 0) im = 0;
	if (ia >= kNa) ia = kNa - 1;
	if (ib >= kNb) ib = kNb - 1;
	if (im >= kNm) im = kNm - 1;
	return (ia * kNb + ib) * kNm + im;
}

static int bracket(const float* axis, int n, float x, float* t)
{
	if (x <= axis[0]) { *t = 0.f; return 0; }
	if (x >= axis[n - 1]) { *t = 1.f; return n - 2; }
	for (int i = 0; i < n - 1; ++i)
	{
		if (x <= axis[i + 1])
		{
			float d = axis[i + 1] - axis[i];
			*t = d > 1e-6f ? (x - axis[i]) / d : 0.f;
			return i;
		}
	}
	*t = 1.f;
	return n - 2;
}

static float tri(const std::vector<float>& tab, int ia, int ib, int im, float ta, float tb, float tm)
{
	float c000 = tab[ix(ia, ib, im)];
	float c001 = tab[ix(ia, ib, im + 1)];
	float c010 = tab[ix(ia, ib + 1, im)];
	float c011 = tab[ix(ia, ib + 1, im + 1)];
	float c100 = tab[ix(ia + 1, ib, im)];
	float c101 = tab[ix(ia + 1, ib, im + 1)];
	float c110 = tab[ix(ia + 1, ib + 1, im)];
	float c111 = tab[ix(ia + 1, ib + 1, im + 1)];
	float c00 = c000 * (1.f - tm) + c001 * tm;
	float c01 = c010 * (1.f - tm) + c011 * tm;
	float c10 = c100 * (1.f - tm) + c101 * tm;
	float c11 = c110 * (1.f - tm) + c111 * tm;
	float c0 = c00 * (1.f - tb) + c01 * tb;
	float c1 = c10 * (1.f - tb) + c11 * tb;
	return c0 * (1.f - ta) + c1 * ta;
}

static AnalogSpec base_spec(const char* code, float sref, float ar, float vh)
{
	AnalogSpec s;
	std::memset(&s, 0, sizeof(s));
	std::strncpy(s.code, code, sizeof(s.code) - 1);
	s.code[sizeof(s.code) - 1] = 0;
	s.Sref = sref; s.AR = ar; s.Vh = vh;
	s.Oswald = 0.80f; s.StallDeg = 18.f; s.AlphaLim = 16.f; s.FadeStart = 22.f;
	s.CLa = 4.2f; s.CL0 = 0.16f; s.CD0 = 0.022f; s.Cma = -0.40f; s.Cm0 = 0.02f;
	s.CYb = -0.70f; s.Clb = -0.08f; s.Cnb = 0.10f;
	s.CLq = 3.4f; s.Cmq = -9.0f; s.ClpStd = -0.42f; s.Clr = 0.12f;
	s.Cnp = -0.08f; s.Cnr = -0.36f; s.CYp = -0.10f; s.CYr = 0.10f;
	s.Cmde = 0.22f; s.CLde = 0.030f; s.Clda = 0.20f;
	s.Cndr = -0.14f; s.CYdr = 0.16f;
	s.CLflap = 0.26f; s.CDflap = 0.050f; s.Cmflap = -0.08f;
	s.CDsb = 0.065f; s.CLsb = -0.030f; s.Cmsb = -0.020f;
	s.CDgear = 0.016f; s.CLgear = -0.020f; s.Cmgear = -0.018f;
	s.CDduct = 0.f; s.Mdd = 0.78f; s.CLmax = 1.40f;
	return s;
}

AnalogBook AnalogBook::bake(const AnalogSpec& s)
{
	AnalogBook b;
	b.code = s.code;
	b.Sref = s.Sref; b.AR = s.AR; b.Vh = s.Vh;
	b.StallDeg = s.StallDeg; b.AlphaLim = s.AlphaLim; b.FadeStart = s.FadeStart;
	b.Cla = s.CLa; b.CL0 = s.CL0; b.Cma = s.Cma; b.CD0 = s.CD0;
	b.CLq = s.CLq; b.Cmq = s.Cmq;
	b.ClpIalas = -s.ClpStd;
	b.Clr = s.Clr; b.Cnp = s.Cnp; b.Cnr = s.Cnr; b.CYp = s.CYp; b.CYr = s.CYr;
	b.Cmde = s.Cmde; b.CLde = s.CLde; b.Clda = s.Clda;
	b.Cndr = -s.Cndr; b.CYdr = -s.CYdr;
	b.CLflap = s.CLflap; b.CDflap = s.CDflap; b.Cmflap = s.Cmflap;
	b.CDsb = s.CDsb; b.CLsb = s.CLsb; b.Cmsb = s.Cmsb;
	b.CDgear = s.CDgear; b.CLgear = s.CLgear; b.Cmgear = s.Cmgear;
	b.CDduct = s.CDduct;
	b.Mdd = s.Mdd > 0.4f ? s.Mdd : 0.78f;
	int n = kNa * kNb * kNm;
	b.CL.resize(n); b.CD.resize(n); b.CY.resize(n);
	b.Cl.resize(n); b.Cm.resize(n); b.Cn.resize(n);
	float e = s.Oswald > 0.5f ? s.Oswald : 0.80f;
	float k = 1.f / (3.14159265f * e * std::max(s.AR, 1.6f));
	float clMax = s.CLmax > 0.4f ? s.CLmax : 1.45f;
	for (int ia = 0; ia < kNa; ++ia)
		for (int ib = 0; ib < kNb; ++ib)
			for (int im = 0; im < kNm; ++im)
			{
				float aDeg = kA[ia], bDeg = kB[ib], mach = kM[im];
				float a = aDeg * Deg2Rad, beta = bDeg * Deg2Rad;
				float cla = s.CLa;
				if (mach < 0.72f)
					cla *= 1.f / std::sqrt(std::max(1.f - mach * mach, 0.28f));
				else if (mach < 1.15f)
					cla *= lerp(1.28f, 0.60f, (mach - 0.72f) / 0.43f);
				else
					cla *= 0.55f;
				float cl = s.CL0 + cla * a;
				float over = std::fabs(aDeg) - s.StallDeg;
				if (over > 0.f)
				{
					float dump = 1.f - 0.48f * clampf(over / 8.f, 0.f, 1.f);
					if (dump < 0.42f) dump = 0.42f;
					cl *= dump;
				}
				if (cl > clMax) cl = clMax;
				if (cl < -clMax * 0.70f) cl = -clMax * 0.70f;
				float cd = s.CD0 + k * cl * cl + 0.012f * std::fabs(beta);
				if (over > 0.f) cd += 0.32f * clampf(over / 10.f, 0.f, 1.f);
				if (mach > b.Mdd) cd += 0.80f * (mach - b.Mdd) * (mach - b.Mdd);
				float cm = s.Cm0 + s.Cma * a;
				if (over > 0.f)
					cm -= 0.035f * signf(aDeg) * clampf(over / 8.f, 0.f, 1.f);
				int i = ix(ia, ib, im);
				b.CL[i] = cl; b.CD[i] = cd; b.CY[i] = s.CYb * beta;
				b.Cl[i] = s.Clb * beta; b.Cm[i] = cm; b.Cn[i] = s.Cnb * beta;
			}
	return b;
}

bool AnalogBook::lookup(float aRad, float bRad, float mach, AnalogCoeff* o) const
{
	if (CL.empty()) return false;
	float ta, tb, tm;
	int ia = bracket(kA, kNa, aRad * Rad2Deg, &ta);
	int ib = bracket(kB, kNb, bRad * Rad2Deg, &tb);
	int im = bracket(kM, kNm, mach, &tm);
	o->CL = tri(CL, ia, ib, im, ta, tb, tm);
	o->CD = tri(CD, ia, ib, im, ta, tb, tm);
	o->CY = tri(CY, ia, ib, im, ta, tb, tm);
	o->Cl = tri(Cl, ia, ib, im, ta, tb, tm);
	o->Cm = tri(Cm, ia, ib, im, ta, tb, tm);
	o->Cn = tri(Cn, ia, ib, im, ta, tb, tm);
	return true;
}

bool AnalogBook::lookupSweep(float aRad, float bRad, float mach, float sweep, AnalogCoeff* o) const
{
	if (!lookup(aRad, bRad, mach, o)) return false;
	if (!swept || sweep < 0.02f) return true;
	AnalogCoeff hi;
	if (!swept->lookup(aRad, bRad, mach, &hi)) return true;
	float t = clampf(sweep, 0.f, 1.f);
	o->CL = lerp(o->CL, hi.CL, t);
	o->CD = lerp(o->CD, hi.CD, t);
	o->CY = lerp(o->CY, hi.CY, t);
	o->Cl = lerp(o->Cl, hi.Cl, t);
	o->Cm = lerp(o->Cm, hi.Cm, t);
	o->Cn = lerp(o->Cn, hi.Cn, t);
	return true;
}

float AnalogBook::polarCL(float aDeg, float mach) const
{
	AnalogCoeff o;
	if (!lookup(aDeg * Deg2Rad, 0.f, mach, &o)) return 0.f;
	return o.CL;
}

float AnalogBook::lerpDer(float sweep, bool mq) const
{
	if (!swept || sweep < 0.02f) return mq ? Cmq : Cla;
	float t = clampf(sweep, 0.f, 1.f);
	return mq ? lerp(Cmq, swept->Cmq, t) : lerp(Cla, swept->Cla, t);
}

float AnalogBook::lerpCD0(float sweep) const
{
	if (!swept || sweep < 0.02f) return CD0;
	return lerp(CD0, swept->CD0, clampf(sweep, 0.f, 1.f));
}

float AnalogBook::lerpStall(float sweep) const
{
	if (!swept || sweep < 0.02f) return StallDeg;
	return lerp(StallDeg, swept->StallDeg, clampf(sweep, 0.f, 1.f));
}

static AnalogBook g_t38, g_a10, g_b1, g_g39, g_su27, g_ov10, g_b2, g_f35b, g_av8b, g_e2, g_v22;
static AnalogBook g_b1s;
static bool g_ready;

static AnalogBook bake_t38()
{
	AnalogSpec s = base_spec("t38", 16.f, 3.75f, 0.42f);
	s.StallDeg = 16.f; s.CLa = 3.80f; s.CL0 = 0.12f; s.CD0 = 0.020f;
	s.Cma = -0.38f; s.Cmq = -8.5f; s.ClpStd = -0.40f; s.Cmde = 0.22f;
	s.Clda = 0.18f; s.CLmax = 1.20f; s.Mdd = 0.82f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_a10()
{
	AnalogSpec s = base_spec("a10", 47.f, 6.54f, 0.55f);
	s.CLa = 5.20f; s.CL0 = 0.28f; s.CD0 = 0.027f; s.Cma = -0.55f;
	s.CYb = -0.85f; s.Clb = -0.12f; s.Cnb = 0.12f; s.Cmq = -12.f;
	s.ClpStd = -0.48f; s.Cnr = -0.40f; s.Clda = 0.22f; s.CLflap = 0.36f;
	s.CLmax = 1.35f; s.Mdd = 0.68f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_b1u()
{
	AnalogSpec s = base_spec("b1", 181.f, 9.60f, 0.50f);
	s.StallDeg = 15.f; s.AlphaLim = 14.f; s.FadeStart = 18.f;
	s.CLa = 5.80f; s.CL0 = 0.22f; s.CD0 = 0.018f; s.Cma = -0.70f;
	s.CYb = -0.90f; s.Clb = -0.14f; s.Cnb = 0.14f; s.CLq = 4.2f; s.Cmq = -14.f;
	s.ClpStd = -0.52f; s.Cnr = -0.45f; s.Cmde = 0.18f; s.Clda = 0.16f;
	s.CLflap = 0.40f; s.CLmax = 1.40f; s.Mdd = 0.70f; s.Oswald = 0.82f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_b1s()
{
	AnalogSpec s = base_spec("b1s", 181.f, 3.50f, 0.38f);
	s.CLa = 3.40f; s.CL0 = 0.14f; s.CD0 = 0.022f; s.Cma = -0.40f;
	s.CYb = -0.60f; s.Clb = -0.06f; s.Cnb = 0.08f; s.CLq = 2.6f; s.Cmq = -8.f;
	s.ClpStd = -0.36f; s.Cnr = -0.30f; s.Cmde = 0.16f; s.Clda = 0.14f;
	s.CLmax = 1.15f; s.Mdd = 0.90f; s.Oswald = 0.72f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_g39()
{
	AnalogSpec s = base_spec("g39", 30.f, 3.20f, 0.28f);
	s.StallDeg = 28.f; s.AlphaLim = 26.f; s.FadeStart = 32.f;
	s.CLa = 3.40f; s.CL0 = 0.18f; s.CD0 = 0.020f; s.Cma = -0.22f;
	s.CYb = -0.55f; s.Clb = -0.06f; s.Cnb = 0.08f; s.Cmq = -7.5f;
	s.ClpStd = -0.26f; s.Cmde = 0.20f; s.Clda = 0.36f;
	s.CLmax = 1.48f; s.Mdd = 0.88f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_su27()
{
	AnalogSpec s = base_spec("su27", 62.f, 3.50f, 0.35f);
	s.StallDeg = 26.f; s.AlphaLim = 24.f; s.FadeStart = 30.f;
	s.CLa = 3.60f; s.CL0 = 0.16f; s.CD0 = 0.018f; s.Cma = -0.24f;
	s.CYb = -0.62f; s.Clb = -0.07f; s.Cnb = 0.11f; s.Cmq = -8.f;
	s.ClpStd = -0.36f; s.Cmde = 0.22f; s.Clda = 0.20f;
	s.CLmax = 1.52f; s.Mdd = 0.86f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_ov10()
{
	AnalogSpec s = base_spec("ov10", 27.f, 5.50f, 0.72f);
	s.StallDeg = 17.f; s.CLa = 4.80f; s.CL0 = 0.22f; s.CD0 = 0.036f;
	s.Cma = -0.72f; s.CYb = -0.88f; s.Clb = -0.14f; s.Cnb = 0.16f;
	s.Cmq = -12.5f; s.ClpStd = -0.48f; s.Cnr = -0.40f; s.Cmde = 0.26f;
	s.Clda = 0.22f; s.CLflap = 0.38f; s.CLmax = 1.22f; s.Mdd = 0.48f; s.Oswald = 0.78f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_b2()
{
	AnalogSpec s = base_spec("b2", 478.f, 5.92f, 0.08f);
	s.StallDeg = 14.f; s.AlphaLim = 14.f; s.FadeStart = 18.f;
	s.CLa = 4.40f; s.CL0 = 0.15f; s.CD0 = 0.016f; s.Cma = -0.16f;
	s.CYb = -0.28f; s.Clb = -0.10f; s.Cnb = 0.036f; s.CLq = 2.2f; s.Cmq = -6.5f;
	s.ClpStd = -0.40f; s.Cnr = -0.22f; s.Cmde = 0.28f; s.Clda = 0.18f;
	s.Cndr = -0.08f; s.CLmax = 1.05f; s.Mdd = 0.80f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_f35b()
{
	AnalogSpec s = base_spec("f35b", 42.7f, 2.66f, 0.22f);
	s.StallDeg = 22.f; s.AlphaLim = 18.f; s.FadeStart = 26.f;
	s.CLa = 3.20f; s.CL0 = 0.14f; s.CD0 = 0.024f; s.Cma = -0.18f;
	s.CYb = -0.50f; s.Clb = -0.05f; s.Cnb = 0.07f; s.Cmq = -6.8f;
	s.ClpStd = -0.30f; s.Cmde = 0.20f; s.Clda = 0.22f; s.CDduct = 0.040f;
	s.CLmax = 1.28f; s.Mdd = 0.90f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_av8b()
{
	AnalogSpec s = base_spec("av8b", 22.6f, 4.00f, 0.40f);
	s.CLa = 4.00f; s.CL0 = 0.20f; s.CD0 = 0.026f; s.Cma = -0.35f;
	s.Cmq = -9.f; s.ClpStd = -0.38f; s.Clda = 0.20f; s.CDduct = 0.040f;
	s.CLmax = 1.22f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_e2()
{
	AnalogSpec s = base_spec("e2", 65.f, 9.17f, 0.55f);
	s.StallDeg = 16.f; s.CLa = 5.60f; s.CL0 = 0.30f; s.CD0 = 0.028f;
	s.Cma = -0.65f; s.CYb = -0.88f; s.Clb = -0.13f; s.Cnb = 0.13f;
	s.Cmq = -13.f; s.ClpStd = -0.50f; s.Cnr = -0.44f; s.Clda = 0.16f;
	s.CDduct = 0.050f; s.CLmax = 1.20f; s.Mdd = 0.62f;
	return AnalogBook::bake(s);
}
static AnalogBook bake_v22()
{
	AnalogSpec s = base_spec("v22", 86.f, 5.50f, 0.35f);
	s.StallDeg = 16.f; s.AlphaLim = 14.f; s.FadeStart = 20.f;
	s.CLa = 4.60f; s.CL0 = 0.18f; s.CD0 = 0.024f; s.Cma = -0.40f;
	s.Cmq = -9.5f; s.ClpStd = -0.40f; s.Clda = 0.18f; s.CDduct = 0.030f;
	s.CLmax = 1.18f; s.Mdd = 0.58f;
	return AnalogBook::bake(s);
}

static void ensure_books()
{
	if (g_ready) return;
	g_t38 = bake_t38(); g_a10 = bake_a10();
	g_b1 = bake_b1u(); g_b1s = bake_b1s(); g_b1.swept = &g_b1s;
	g_g39 = bake_g39(); g_su27 = bake_su27(); g_ov10 = bake_ov10();
	g_b2 = bake_b2(); g_f35b = bake_f35b(); g_av8b = bake_av8b();
	g_e2 = bake_e2(); g_v22 = bake_v22();
	g_ready = true;
}

AnalogId parse_analog(const char* s)
{
	if (!s) return AnalogId::T38;
	if (std::strcmp(s, "a10") == 0) return AnalogId::A10;
	if (std::strcmp(s, "b1") == 0) return AnalogId::B1;
	if (std::strcmp(s, "g39") == 0) return AnalogId::G39;
	if (std::strcmp(s, "su27") == 0) return AnalogId::Su27;
	if (std::strcmp(s, "ov10") == 0) return AnalogId::Ov10;
	if (std::strcmp(s, "b2") == 0) return AnalogId::B2;
	if (std::strcmp(s, "f35b") == 0) return AnalogId::F35b;
	if (std::strcmp(s, "av8b") == 0) return AnalogId::Av8b;
	if (std::strcmp(s, "e2") == 0) return AnalogId::E2;
	if (std::strcmp(s, "v22") == 0) return AnalogId::V22;
	return AnalogId::T38;
}

AirframeKind parse_kind(const char* s)
{
	if (!s) return AirframeKind::Jet;
	if (std::strcmp(s, "prop") == 0) return AirframeKind::Prop;
	if (std::strcmp(s, "gripen") == 0) return AirframeKind::Gripen;
	if (std::strcmp(s, "flanker") == 0) return AirframeKind::Flanker;
	if (std::strcmp(s, "aew") == 0) return AirframeKind::Aew;
	if (std::strcmp(s, "wing") == 0) return AirframeKind::Wing;
	if (std::strcmp(s, "warthog") == 0) return AirframeKind::Warthog;
	if (std::strcmp(s, "stovl") == 0) return AirframeKind::Stovl;
	if (std::strcmp(s, "bone") == 0) return AirframeKind::Bone;
	return AirframeKind::Jet;
}

const AnalogBook* book_of(AnalogId id)
{
	ensure_books();
	switch (id)
	{
	case AnalogId::A10: return &g_a10;
	case AnalogId::B1: return &g_b1;
	case AnalogId::G39: return &g_g39;
	case AnalogId::Su27: return &g_su27;
	case AnalogId::Ov10: return &g_ov10;
	case AnalogId::B2: return &g_b2;
	case AnalogId::F35b: return &g_f35b;
	case AnalogId::Av8b: return &g_av8b;
	case AnalogId::E2: return &g_e2;
	case AnalogId::V22: return &g_v22;
	default: return &g_t38;
	}
}

const char* analog_code(AnalogId id)
{
	const AnalogBook* b = book_of(id);
	return b->code.c_str();
}

bool uses_hover(AirframeKind k)
{
	return k == AirframeKind::Stovl || k == AirframeKind::Aew;
}

} // namespace ialas
