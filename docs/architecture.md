# Runtime contract
Content pallet and managed plugin are separate deliverables. Core holds pure state and does not reference Unity or IL2CPP. The future plugin owns one Vessel per spawned container, and one BiteState per edible object. Unity adapters pass measured nozzle/up dot product, elapsed simulation time, cap state and mouth proximity; raycasts choose a receiver and the core accounts for accepted and spilled liquid. Apply mass in kilograms. Rendering reads Fill and Contents; visual effects do not determine actual transferred volume.

Prefab contract (planned): root stable identifier; rigidbody and supported Marrow grip; PourPoint with outward local up axis; cap joint with calibrated angle; liquid mesh and receiver trigger; edible stage children and audio emitters. Bind on spawn and unbind on despawn. Runtime component registration and object pooling must be verified against exact Patch 6 interop DLLs. Avoid frame allocations and skip inactive work, but keep ticking inverted open vessels even when at rest.

CI at this milestone tests pure simulation only; no Quest runtime or content bundle is built. No proprietary game binaries should enter this repository.
