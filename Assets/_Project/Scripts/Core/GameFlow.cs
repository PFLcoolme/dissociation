using System.Collections;
using Dissociation.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dissociation.Core
{
    public enum GameState
    {
        Boot,
        Title,
        MirrorChapter
    }

    /// <summary>
    /// 最小游戏流程：Boot -> Title -> MirrorChapter。
    /// 负责场景切换与跨场景加载动画，不承载玩法逻辑。
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Boot;
        public bool IsLoading { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            BgmPlayer.Ensure();
        }

        public void LoadTitle()
        {
            LoadScene("Title", GameState.Title);
        }

        public void LoadMirrorChapter()
        {
            LoadScene("MirrorChapter", GameState.MirrorChapter);
        }

        private void LoadScene(string sceneName, GameState state)
        {
            if (IsLoading)
            {
                return;
            }

            StartCoroutine(LoadSceneRoutine(sceneName, state));
        }

        private IEnumerator LoadSceneRoutine(string sceneName, GameState state)
        {
            IsLoading = true;

            LoadingScreen loading = LoadingScreen.Show();
            yield return null;

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (operation != null)
            {
                operation.allowSceneActivation = false;
                float started = Time.unscaledTime;

                while (operation.progress < 0.9f)
                {
                    loading.SetProgress(operation.progress / 0.9f);
                    yield return null;
                }

                loading.SetProgress(1f);
                while (Time.unscaledTime - started < 0.75f)
                {
                    yield return null;
                }

                operation.allowSceneActivation = true;
                while (!operation.isDone)
                {
                    yield return null;
                }
            }

            yield return loading.FadeOut();

            State = state;
            IsLoading = false;
        }
    }
}
