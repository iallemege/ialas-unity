/* IALAS native plant. Body axes: +X right, +Y up, +Z forward.
   +Cm / +de nose-up. +Cl / +da right roll. Moments in N·m. */
#ifndef IALAS_H
#define IALAS_H

#ifdef __cplusplus
extern "C" {
#endif

typedef struct IalasFixed IalasFixed;
typedef struct IalasRotor IalasRotor;

typedef struct IalasFixedIn
{
	float dt;
	float alt_m;
	float u, v, w;     /* body velocity */
	float wx, wy, wz;  /* body rate about X,Y,Z */
	float stick_p;     /* aft = nose-up */
	float stick_r;     /* right */
	float stick_y;     /* right pedal */
	float throttle;
	float flap;
	float sweep;
	float duct;
	float brake;
	int gear;
	int wow;
} IalasFixedIn;

typedef struct IalasFixedOut
{
	float Fx, Fy, Fz;
	float Tx, Ty, Tz;
	float CL, CD;
	float alpha_deg, beta_deg;
	char src[16];
} IalasFixedOut;

typedef struct IalasRotorIn
{
	float dt;
	float alt_m;
	float vx, vy, vz;  /* disk-frame velocity: x fwd, y right, z along disk normal (up) */
	float collective;
	float cyclic_p;
	float cyclic_r;
} IalasRotorIn;

typedef struct IalasRotorOut
{
	float Fx, Fy, Fz;  /* disk frame */
	float Tx, Ty, Tz;
	float thrust;
	float mu;
	float vrs;
} IalasRotorOut;

IalasFixed* ialas_fixed_create(const char* analog, const char* kind,
	float S, float span, float length,
	float mass, float Ixx, float Iyy, float Izz,
	float max_thrust);

void ialas_fixed_destroy(IalasFixed* p);

void ialas_fixed_step(IalasFixed* p, const IalasFixedIn* in, IalasFixedOut* out);

IalasRotor* ialas_rotor_create(int blades, float radius, float hub,
	float rpm, int direction, float lift_number,
	float col_travel, float cyc_travel, float washout);

void ialas_rotor_destroy(IalasRotor* r);

void ialas_rotor_step(IalasRotor* r, const IalasRotorIn* in, IalasRotorOut* out);

#ifdef __cplusplus
}
#endif

#endif
