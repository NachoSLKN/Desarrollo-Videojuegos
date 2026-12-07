using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class CasaHandPose : MonoBehaviour
{
    [SerializeField] private bool left;
    [SerializeField] private Animator animator;
    private InputAction grip, trigger;
    private static readonly int Grip = Animator.StringToHash("Grip");
    private static readonly int Trigger = Animator.StringToHash("Trigger");

    private void OnEnable()
    {
        if (grip == null)
        {
            string hand = left ? "LeftHand" : "RightHand";
            grip = new InputAction(binding: "<XRController>{" + hand + "}/{Grip}");
            trigger = new InputAction(binding: "<XRController>{" + hand + "}/{Trigger}");
        }
        grip.Enable();
        trigger.Enable();
    }

    private void Update()
    {
        animator.SetFloat(Grip, grip.ReadValue<float>());
        animator.SetFloat(Trigger, trigger.ReadValue<float>());
    }

    private void OnDisable()
    {
        grip?.Disable();
        trigger?.Disable();
    }

    private void OnDestroy()
    {
        grip?.Dispose();
        trigger?.Dispose();
    }
}