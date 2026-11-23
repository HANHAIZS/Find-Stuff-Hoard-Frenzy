using System;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace ClutterHunt
{
    public interface ISceneLoadingOperation
    {
        float Progress { get; }
        bool IsDone { get; }
        bool AllowActivation { get; set; }
        event Action Completed;
    }
    public interface ISceneLoadingGateway : QFramework.IUtility
    {
        string ActiveSceneName { get; }
        bool CanLoad(string scene);
        ISceneLoadingOperation Load(string scene, bool holdActivation);
    }
    // Unity-only adapter; product progress, charging and completion policy live in the navigation System.
    public sealed class SceneLoadingGateway : ISceneLoadingGateway
    {
        public string ActiveSceneName => SceneManager.GetActiveScene().name;
        public bool CanLoad(string scene) => Application.CanStreamedLevelBeLoaded(scene);
        public ISceneLoadingOperation Load(string scene, bool holdActivation)
        {
            var operation=SceneManager.LoadSceneAsync(scene);
            if(operation==null)throw new InvalidOperationException("Unity did not create a scene-load operation.");
            operation.allowSceneActivation=!holdActivation;
            return new Operation(operation);
        }
        private sealed class Operation : ISceneLoadingOperation
        {
            private readonly AsyncOperation operation;
            public Operation(AsyncOperation operation)
            {
                this.operation=operation;operation.completed+=_=>Completed?.Invoke();
            }
            public float Progress=>operation.progress;
            public bool IsDone=>operation.isDone;
            public bool AllowActivation {get=>operation.allowSceneActivation;set=>operation.allowSceneActivation=value;}
            public event Action Completed;
        }
    }
}
