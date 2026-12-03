using UnityEngine;

namespace FogCity
{
    internal sealed class PatrickMotor : MonoBehaviour
    {
        private FogCityTuning tuning;
        private CharacterController controller;
        private PaperPatrick character;
        private Transform facing;
        private float verticalSpeed;
        private float gait;
        private float walkBlend;
        private float landing;
        private bool grounded;

        internal float Yaw => facing.eulerAngles.y;
        internal bool Grounded => grounded;
        internal bool Stepped { get; private set; }
        internal bool Landed { get; private set; }

        internal void Build(FogCityTuning settings)
        {
            tuning = settings;
            gameObject.layer = 2;
            controller = gameObject.AddComponent<CharacterController>();
            controller.height = 1.66f;
            controller.center = Vector3.up * .83f;
            controller.radius = .29f;
            controller.skinWidth = .035f;
            controller.stepOffset = .32f;
            controller.slopeLimit = 46f;
            controller.minMoveDistance = 0f;

            facing = new GameObject("Patrick facing").transform;
            facing.SetParent(transform, false);
            character = PaperPatrick.Build(facing);
        }

        internal void Place(Vector3 position, float yaw)
        {
            controller.enabled = false;
            transform.position = position;
            facing.rotation = Quaternion.Euler(0f, yaw, 0f);
            controller.enabled = true;
            grounded = false;
            verticalSpeed = -2f;
            walkBlend = landing = gait = 0f;
            Stepped = Landed = false;
            character.Pose(0f, 0f, true, 0f, 0f, 1f);
        }

        internal void Tick(Vector3 direction, bool jump, float dt, float motionScale, Camera camera)
        {
            direction = Vector3.ClampMagnitude(direction, 1f);
            if (direction.sqrMagnitude > .001f)
            {
                Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
                facing.rotation = Quaternion.RotateTowards(facing.rotation, target, tuning.turnSpeed * dt);
            }

            float speed = Mathf.Max(.1f, tuning.walkSpeed);
            float gravity = Mathf.Max(1f, tuning.gravity);
            bool wasGrounded = grounded;
            bool jumped = jump && grounded;
            if (jumped)
                verticalSpeed = Mathf.Sqrt(2f * gravity * Mathf.Max(.01f, tuning.jumpHeight));
            else if (grounded)
                verticalSpeed = -3f;
            else
                verticalSpeed = Mathf.Max(-35f, verticalSpeed - gravity * dt);

            Vector3 before = transform.position;
            CollisionFlags collisions = controller.Move((direction * speed + Vector3.up * verticalSpeed) * dt);
            if ((collisions & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;
            grounded = (collisions & CollisionFlags.Below) != 0 && verticalSpeed <= 0f;
            Landed = grounded && !wasGrounded && verticalSpeed < -4f;

            Vector3 offset = transform.position - before;
            offset.y = 0f;
            float distance = offset.magnitude;
            float oldGait = gait;
            if (grounded)
                gait += distance * 5.7f;
            Stepped = grounded && distance > .001f &&
                      Mathf.FloorToInt(oldGait / Mathf.PI) != Mathf.FloorToInt(gait / Mathf.PI);
            if (gait >= Mathf.PI * 2f)
                gait %= Mathf.PI * 2f;

            walkBlend = Mathf.MoveTowards(walkBlend, Mathf.Clamp01(distance / (speed * dt)), dt * 8f);
            landing = Landed ? 1f : Mathf.MoveTowards(landing, 0f, dt * 6.5f);
            character.Pose(gait, walkBlend, grounded, verticalSpeed, landing, motionScale);

            var eyePlane = new Plane(Vector3.up, transform.position + Vector3.up * 1.21f);
            Ray pointer = camera.ScreenPointToRay(Input.mousePosition);
            if (eyePlane.Raycast(pointer, out float range))
                character.LookAt(pointer.GetPoint(range), dt, tuning.gazeResponse);
        }
    }
}
