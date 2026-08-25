/* Skybolt engine plugin: IALAS analog / BEMT forces on Bullet dynamicBody.
   Copy this folder next to SkyboltEnginePlugins and add_subdirectory, or
   point IALAS_NATIVE_DIR at native/. */

#include <ialas/ialas.h>

#include <SkyboltEngine/ComponentFactory.h>
#include <SkyboltEngine/EngineRoot.h>
#include <SkyboltEngine/Plugin/Plugin.h>
#include <SkyboltSim/Components/ControlInputsComponent.h>
#include <SkyboltSim/Components/DynamicBodyComponent.h>
#include <SkyboltSim/Components/Motion.h>
#include <SkyboltSim/Components/Node.h>
#include <SkyboltSim/Entity.h>
#include <SkyboltSim/JsonHelpers.h>
#include <SkyboltSim/Spatial/GreatCircle.h>
#include <SkyboltCommon/Expected.h>

#include <boost/dll/alias.hpp>
#include <nlohmann/json.hpp>

#include <algorithm>
#include <cstring>
#include <memory>
#include <string>

namespace skybolt {
using namespace sim;

/* Skybolt body is X forward, Y right, Z down.
   IALAS body is X right, Y up, Z forward. */
static void ned_to_ialas_vel(const Vector3& ned, IalasFixedIn* in)
{
	in->u = (float)ned.y;
	in->v = (float)(-ned.z);
	in->w = (float)ned.x;
}

static void ned_to_ialas_rate(const Vector3& wNed, IalasFixedIn* in)
{
	in->wx = (float)wNed.y;
	in->wy = (float)(-wNed.z);
	in->wz = (float)wNed.x;
}

static Vector3 ialas_force_to_ned(const IalasFixedOut& o)
{
	return Vector3(o.Fz, o.Fx, -o.Fy);
}

static Vector3 ialas_torque_to_ned(const IalasFixedOut& o)
{
	return Vector3(o.Tz, o.Tx, -o.Ty);
}

static double altitudeMsl(const Vector3& position)
{
	return glm::length(position) - earthRadius();
}

static void syncUnitFloat(ControlInputFloatPtr a, ControlInputFloatPtr b, float* lastA, float* lastB)
{
	if (a->value != *lastA)
		b->value = a->value;
	else if (b->value != *lastB)
		a->value = b->value;
	*lastA = a->value;
	*lastB = b->value;
}

class IalasAircraftComponent : public Component
{
public:
	IalasAircraftComponent(Entity* entity, IalasFixed* plant) :
		mEntity(entity), mPlant(plant)
	{
		auto controls = entity->getFirstComponentRequired<ControlInputsComponent>();
		mStick = controls->createOrGet("stick", glm::vec2(0.0f), posNegUnitRange<glm::vec2>());
		mThrottle = controls->createOrGet("throttle", 0.7f);
		mCollective = controls->createOrGet("collective", 0.7f);
		mPedal = controls->createOrGet("pedal", 0.0f, posNegUnitRange<float>());
		mLastThrottle = mThrottle->value;
		mLastCollective = mCollective->value;
	}

	~IalasAircraftComponent() override
	{
		ialas_fixed_destroy(mPlant);
	}

	void advanceSimTime(SecondsD newTime, SecondsD dt) override
	{
		(void)newTime;
		mDt += dt;
	}

	SKYBOLT_BEGIN_REGISTER_UPDATE_HANDLERS
		SKYBOLT_REGISTER_UPDATE_HANDLER(UpdateStage::PreDynamicsSubStep, updatePreDynamics)
	SKYBOLT_END_REGISTER_UPDATE_HANDLERS

	void updatePreDynamics()
	{
		SecondsD dt = 0;
		std::swap(mDt, dt);

		auto* node = mEntity->getFirstComponent<Node>().get();
		auto* motion = mEntity->getFirstComponent<Motion>().get();
		auto* body = mEntity->getFirstComponent<DynamicBodyComponent>().get();
		if (!node || !motion || !body || !mPlant)
			return;

		Quaternion q = node->getOrientation();
		Vector3 velBody = glm::inverse(q) * motion->linearVelocity;
		Vector3 wBody = glm::inverse(q) * motion->angularVelocity;

		syncUnitFloat(mThrottle, mCollective, &mLastThrottle, &mLastCollective);

		IalasFixedIn in;
		std::memset(&in, 0, sizeof(in));
		in.dt = (float)dt;
		if (in.dt < 0.001f)
			in.dt = 0.02f;
		in.alt_m = (float)altitudeMsl(node->getPosition());
		ned_to_ialas_vel(velBody, &in);
		ned_to_ialas_rate(wBody, &in);
		/* FlightSimApp stick.y: positive aft. IALAS stick_p: aft = nose-up. */
		in.stick_r = mStick->value.x;
		in.stick_p = mStick->value.y;
		in.stick_y = mPedal->value;
		in.throttle = mThrottle->value;
		in.gear = 0;
		in.wow = 0;

		IalasFixedOut out;
		ialas_fixed_step(mPlant, &in, &out);

		body->applyCentralForce(q * ialas_force_to_ned(out));
		body->applyTorque(q * ialas_torque_to_ned(out));
	}

private:
	Entity* mEntity;
	IalasFixed* mPlant;
	SecondsD mDt = 0;
	float mLastThrottle = 0.7f;
	float mLastCollective = 0.7f;
	ControlInputVec2Ptr mStick;
	ControlInputFloatPtr mThrottle;
	ControlInputFloatPtr mCollective;
	ControlInputFloatPtr mPedal;
};

class IalasRotorComponent : public Component
{
public:
	IalasRotorComponent(Entity* entity, IalasRotor* rotor, Vector3 posRel, Quaternion oriRel, bool tail) :
		mEntity(entity), mRotor(rotor), mPosRel(posRel), mOriRel(oriRel), mTail(tail)
	{
		auto controls = entity->getFirstComponentRequired<ControlInputsComponent>();
		mStick = controls->createOrGet("stick", glm::vec2(0.0f), posNegUnitRange<glm::vec2>());
		mCollective = controls->createOrGet("collective", 0.55f);
		mThrottle = controls->createOrGet("throttle", 0.55f);
		mPedal = controls->createOrGet("pedal", 0.0f, posNegUnitRange<float>());
		mLastCollective = mCollective->value;
		mLastThrottle = mThrottle->value;
	}

	~IalasRotorComponent() override
	{
		ialas_rotor_destroy(mRotor);
	}

	void advanceSimTime(SecondsD newTime, SecondsD dt) override
	{
		(void)newTime;
		mDt += dt;
	}

	SKYBOLT_BEGIN_REGISTER_UPDATE_HANDLERS
		SKYBOLT_REGISTER_UPDATE_HANDLER(UpdateStage::PreDynamicsSubStep, updatePreDynamics)
	SKYBOLT_END_REGISTER_UPDATE_HANDLERS

	void updatePreDynamics()
	{
		SecondsD dt = 0;
		std::swap(mDt, dt);

		auto* node = mEntity->getFirstComponent<Node>().get();
		auto* motion = mEntity->getFirstComponent<Motion>().get();
		auto* body = mEntity->getFirstComponent<DynamicBodyComponent>().get();
		if (!node || !motion || !body || !mRotor)
			return;

		syncUnitFloat(mCollective, mThrottle, &mLastCollective, &mLastThrottle);

		Quaternion qBody = node->getOrientation();
		Quaternion qDisk = qBody * mOriRel;
		Vector3 velDisk = glm::inverse(qDisk) * motion->linearVelocity;

		IalasRotorIn in;
		std::memset(&in, 0, sizeof(in));
		in.dt = (float)dt;
		if (in.dt < 0.001f)
			in.dt = 0.02f;
		in.alt_m = (float)altitudeMsl(node->getPosition());
		/* C API disk: x fwd, y right, z along +normal (up).
		   Skybolt disk after oriRel: X fwd, Y right, Z down ⇒ up = -Z. */
		in.vx = (float)velDisk.x;
		in.vy = (float)velDisk.y;
		in.vz = (float)(-velDisk.z);
		if (mTail)
		{
			in.collective = mPedal->value * 0.85f + 0.15f;
			in.cyclic_p = 0.f;
			in.cyclic_r = 0.f;
		}
		else
		{
			in.collective = mCollective->value * 2.f - 1.f;
			in.cyclic_p = mStick->value.y;
			in.cyclic_r = mStick->value.x;
		}

		IalasRotorOut out;
		ialas_rotor_step(mRotor, &in, &out);

		Vector3 Fdisk(out.Fx, out.Fy, -out.Fz);
		Vector3 Tdisk(out.Tx, out.Ty, -out.Tz);
		body->applyForce(qDisk * Fdisk, qBody * mPosRel);
		body->applyTorque(qDisk * Tdisk);
	}

private:
	Entity* mEntity;
	IalasRotor* mRotor;
	Vector3 mPosRel;
	Quaternion mOriRel;
	bool mTail;
	SecondsD mDt = 0;
	float mLastCollective = 0.55f;
	float mLastThrottle = 0.55f;
	ControlInputVec2Ptr mStick;
	ControlInputFloatPtr mCollective;
	ControlInputFloatPtr mThrottle;
	ControlInputFloatPtr mPedal;
};

static sim::ComponentPtr loadAircraft(Entity* entity, const ComponentFactoryContext&, const nlohmann::json& json)
{
	std::string analog = json.value("analog", std::string("g39"));
	std::string kind = json.value("kind", std::string("gripen"));
	float S = json.value("S", 30.0f);
	float span = json.value("span", 8.4f);
	float length = json.value("length", 14.1f);
	float mass = 9000.f;
	float Ixx = 40000.f, Iyy = 80000.f, Izz = 100000.f;
	if (auto body = entity->getFirstComponent<DynamicBodyComponent>())
		mass = (float)body->getMass();
	if (json.contains("momentOfInertia"))
	{
		/* JSON is Skybolt body (X fwd, Y right, Z down). IALAS is (X right, Y up, Z fwd). */
		Vector3 moi = readVector3(json.at("momentOfInertia"));
		Ixx = (float)moi.y;
		Iyy = (float)moi.z;
		Izz = (float)moi.x;
	}
	float thrust = json.value("maxThrust", 95000.0f);
	IalasFixed* plant = ialas_fixed_create(analog.c_str(), kind.c_str(), S, span, length, mass, Ixx, Iyy, Izz, thrust);
	return std::make_shared<IalasAircraftComponent>(entity, plant);
}

static sim::ComponentPtr loadRotor(Entity* entity, const nlohmann::json& json, bool tail)
{
	int blades = json.value("blades", json.value("bladeCount", 4));
	float radius = json.value("diskRadius", json.value("radius", 6.2f));
	float rpm = json.value("maxRpm", 300.0f);
	int dir = json.value("direction", 1);
	float lift = json.value("liftNumber", tail ? 0.010f : 0.0135f);
	Vector3 prel = readOptionalVector3(json, "positionRelBody");
	Quaternion ori = readOptionalQuaternion(json, "orientationRelBody");
	IalasRotor* r = ialas_rotor_create(blades, radius, 0.45f, rpm, dir, lift, 14.f, 8.f, 8.f);
	return std::make_shared<IalasRotorComponent>(entity, r, prel, ori, tail);
}

const std::string kAircraft = "ialasAircraft";
const std::string kMainRotor = "ialasMainRotor";
const std::string kTailRotor = "ialasTailRotor";

class IalasPlugin : public Plugin
{
public:
	IalasPlugin(const PluginConfig& config) :
		mReg(valueOrThrowException(getExpectedRegistry<ComponentFactoryRegistry>(*config.engineRoot->factoryRegistries)))
	{
		(*mReg)[kAircraft] = std::make_shared<ComponentFactoryFunctionAdapter>(loadAircraft);
		(*mReg)[kMainRotor] = std::make_shared<ComponentFactoryFunctionAdapter>([](Entity* e, const ComponentFactoryContext&, const nlohmann::json& j) {
			return loadRotor(e, j, false);
		});
		(*mReg)[kTailRotor] = std::make_shared<ComponentFactoryFunctionAdapter>([](Entity* e, const ComponentFactoryContext&, const nlohmann::json& j) {
			return loadRotor(e, j, true);
		});
	}

	~IalasPlugin()
	{
		mReg->erase(kAircraft);
		mReg->erase(kMainRotor);
		mReg->erase(kTailRotor);
	}

private:
	ComponentFactoryRegistryPtr mReg;
};

namespace plugins {

std::shared_ptr<Plugin> createEnginePlugin(const PluginConfig& config)
{
	return std::make_shared<IalasPlugin>(config);
}

BOOST_DLL_ALIAS(plugins::createEnginePlugin, createEnginePlugin)

} // namespace plugins
} // namespace skybolt
