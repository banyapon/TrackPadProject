using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class SceneClass : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private string citySceneName = "city";
    [SerializeField] private string defaultAdditiveSceneName = "dogpaddle";

    private bool isLoading;

    public void LoadCity()
    {
        LoadCityWithScene(defaultAdditiveSceneName);
    }

    public void LoadCityWithScene(string additiveSceneName)
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        SceneTransitionRequest.SetCityAdditiveScenes(additiveSceneName);
        SceneManager.LoadScene(citySceneName, LoadSceneMode.Single);
    }

    public void LoadDogpaddle()
    {
        LoadCityWithScene("dogpaddle");
    }

    public void LoadDragngo()
    {
        LoadCityWithScene("dragngo");
    }

    public void LoadSpline()
    {
        LoadCityWithScene("spline");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        LoadCity();
    }

    private void OnMouseDown()
    {
        LoadCity();
    }
}

public static class SceneTransitionRequest
{
    private static readonly string[] DefaultCityAdditiveScenes =
    {
        "dogpaddle",
        "dragngo",
        "spline"
    };

    private static string[] pendingCityAdditiveScenes = DefaultCityAdditiveScenes;

    public static void SetCityAdditiveScenes(params string[] sceneNames)
    {
        pendingCityAdditiveScenes = Normalize(sceneNames);
    }

    public static string[] ConsumeCityAdditiveScenes()
    {
        var scenesToLoad = pendingCityAdditiveScenes ?? DefaultCityAdditiveScenes;
        pendingCityAdditiveScenes = DefaultCityAdditiveScenes;
        return scenesToLoad;
    }

    private static string[] Normalize(string[] sceneNames)
    {
        if (sceneNames == null || sceneNames.Length == 0)
        {
            return DefaultCityAdditiveScenes;
        }

        var normalized = sceneNames
            .Where(sceneName => !string.IsNullOrWhiteSpace(sceneName))
            .Select(sceneName => sceneName.Trim())
            .ToArray();

        return normalized.Length > 0 ? normalized : DefaultCityAdditiveScenes;
    }
}

public class CityAdditiveLoader : MonoBehaviour
{
    [SerializeField] private string titleSceneName = "Title";

    private static bool isSceneLoadedHookRegistered;
    private bool hasLoadedAdditiveScenes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoadedHook()
    {
        if (isSceneLoadedHookRegistered)
        {
            return;
        }

        SceneManager.sceneLoaded += HandleSceneLoaded;
        isSceneLoadedHookRegistered = true;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "city")
        {
            return;
        }

        if (Object.FindFirstObjectByType<CityAdditiveLoader>() != null)
        {
            return;
        }

        new GameObject("[CityAdditiveLoader]").AddComponent<CityAdditiveLoader>();
    }

    private void Start()
    {
        if (hasLoadedAdditiveScenes)
        {
            return;
        }

        hasLoadedAdditiveScenes = true;
        StartCoroutine(LoadAdditiveScenesRoutine(SceneTransitionRequest.ConsumeCityAdditiveScenes()));
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SceneManager.LoadScene(titleSceneName, LoadSceneMode.Single);
        }
    }

    private IEnumerator LoadAdditiveScenesRoutine(string[] additiveScenes)
    {
        if (additiveScenes == null)
        {
            yield break;
        }

        foreach (string sceneName in additiveScenes)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                continue;
            }

            if (SceneManager.GetSceneByName(sceneName).isLoaded)
            {
                continue;
            }

            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            while (loadOperation != null && !loadOperation.isDone)
            {
                yield return null;
            }
        }
    }
}
