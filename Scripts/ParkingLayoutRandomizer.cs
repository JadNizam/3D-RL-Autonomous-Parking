using UnityEngine;

public class ParkingLayoutRandomizer : MonoBehaviour
{
    [Header("Randomization")]
    public bool enableRandomization = true;

    [Range(0f, 1f)]
    public float occupancyProbability = 0.6f;

    [Header("Parked Cars Setup")]
    [Tooltip("Assign parked car GameObjects manually (position them in parking spots first)")]
    public GameObject[] parkedCars;

    [Header("Auto-Find (Optional)")]
    [Tooltip("If assigned, finds all child GameObjects under this parent")]
    public Transform parkedCarsParent;

    [Tooltip("If true, finds all GameObjects with this tag")]
    public bool autoFindByTag = false;
    public string parkedCarTag = "ParkedCar";

    void Awake()
    {
        Random.InitState(System.DateTime.Now.Millisecond + GetInstanceID());

        // Auto-find parked cars if not manually assigned
        if (parkedCars == null || parkedCars.Length == 0)
        {
            if (parkedCarsParent != null)
            {
                int childCount = parkedCarsParent.childCount;
                parkedCars = new GameObject[childCount];
                for (int i = 0; i < childCount; i++)
                {
                    parkedCars[i] = parkedCarsParent.GetChild(i).gameObject;
                }
                Debug.Log($"Found {parkedCars.Length} parked cars under parent '{parkedCarsParent.name}'");
            }
            else if (autoFindByTag)
            {
                parkedCars = GameObject.FindGameObjectsWithTag(parkedCarTag);
                Debug.Log($"Auto-found {parkedCars.Length} parked cars with tag '{parkedCarTag}'");
            }
        }

        if (parkedCars == null || parkedCars.Length == 0)
        {
            Debug.LogWarning("ParkingLayoutRandomizer: No parked cars assigned!");
        }
    }

    public void Randomize()
    {
        if (!enableRandomization || parkedCars == null)
            return;

        int occupied = 0;

        foreach (GameObject car in parkedCars)
        {
            if (car == null) continue;

            bool shouldBeActive = Random.value < occupancyProbability;
            car.SetActive(shouldBeActive);

            if (shouldBeActive) occupied++;
        }

        Debug.Log($"Parked cars active: {occupied}/{parkedCars.Length}");
    }
}
