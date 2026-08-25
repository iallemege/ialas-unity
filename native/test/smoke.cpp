#include <ialas/ialas.h>
#include <cmath>
#include <cstdio>

int main()
{
	IalasFixed* jet = ialas_fixed_create("g39", "gripen", 30.f, 8.4f, 14.1f, 9000.f, 40000.f, 90000.f, 110000.f, 95000.f);
	if (!jet)
	{
		std::fprintf(stderr, "ialas_fixed_create failed\n");
		return 1;
	}
	IalasFixedIn in = {};
	in.dt = 0.02f;
	in.alt_m = 200.f;
	in.w = 120.f;
	in.throttle = 0.7f;
	IalasFixedOut out = {};
	ialas_fixed_step(jet, &in, &out);
	ialas_fixed_destroy(jet);
	if (!(out.Fz > 1000.f) || !std::isfinite(out.Fy) || !std::isfinite(out.Tz))
	{
		std::fprintf(stderr, "jet step looked empty: F=(%f,%f,%f) T=(%f,%f,%f) CL=%f\n",
			out.Fx, out.Fy, out.Fz, out.Tx, out.Ty, out.Tz, out.CL);
		return 2;
	}

	IalasRotor* rotor = ialas_rotor_create(4, 6.2f, 0.45f, 300.f, 1, 0.0135f, 14.f, 8.f, 8.f);
	if (!rotor)
	{
		std::fprintf(stderr, "ialas_rotor_create failed\n");
		return 3;
	}
	IalasRotorIn rin = {};
	rin.dt = 0.02f;
	rin.alt_m = 50.f;
	rin.collective = 0.2f;
	IalasRotorOut rout = {};
	for (int i = 0; i < 40; ++i)
		ialas_rotor_step(rotor, &rin, &rout);
	ialas_rotor_destroy(rotor);
	if (!(rout.Fz > 100.f) || !std::isfinite(rout.thrust))
	{
		std::fprintf(stderr, "rotor step looked empty: Fz=%f thrust=%f\n", rout.Fz, rout.thrust);
		return 4;
	}

	std::printf("ok jet Fz=%.0f CL=%.2f a=%.1f  rotor Fz=%.0f thrust=%.0f\n",
		out.Fz, out.CL, out.alpha_deg, rout.Fz, rout.thrust);
	return 0;
}
