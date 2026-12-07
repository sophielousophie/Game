using UnityEngine;

[RequireComponent(typeof(EnergyManager))]
public class TimeFlapController : MonoBehaviour
{
    [Header("Time Flap Settings")]

    [SerializeField, Range(0.01f, 1f)]
    private float slowTimeScale = 0.35f;

    [SerializeField]
    private float energyCostPerSecond = 10f;

    [Header("Visual Effects")]
[   SerializeField] private GameObject timeFlapEffects;

    private EnergyManager energyManager;

    public static float WorldSpeedMultiplier
    {
        get;
        private set;
    } = 1f;

    public bool IsTimeFlapActive { get; private set; }

    private void Awake()
    {
        energyManager = GetComponent<EnergyManager>();
        WorldSpeedMultiplier = 1f;
        if (timeFlapEffects != null)
        timeFlapEffects.SetActive(false);
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        bool shiftPressed =
            Input.GetKey(KeyCode.LeftShift) ||
            Input.GetKey(KeyCode.RightShift);

        if (shiftPressed && energyManager.CurrentEnergy > 0f)
        {
            ActivateTimeFlap();

            float energyCost =
                energyCostPerSecond * Time.deltaTime;

            energyCost = Mathf.Min(
                energyCost,
                energyManager.CurrentEnergy
            );

            energyManager.TryUseEnergy(energyCost);

            if (energyManager.CurrentEnergy <= 0f)
                DeactivateTimeFlap();
        }
        else
        {
            DeactivateTimeFlap();
        }
    }

private void ActivateTimeFlap()
{
    IsTimeFlapActive = true;
    WorldSpeedMultiplier = slowTimeScale;

    if (timeFlapEffects != null)
        timeFlapEffects.SetActive(true);
}

public void DeactivateTimeFlap()
{
    IsTimeFlapActive = false;
    WorldSpeedMultiplier = 1f;

    if (timeFlapEffects != null)
        timeFlapEffects.SetActive(false);
}

    private void OnDisable()
    {
        DeactivateTimeFlap();
    }
}