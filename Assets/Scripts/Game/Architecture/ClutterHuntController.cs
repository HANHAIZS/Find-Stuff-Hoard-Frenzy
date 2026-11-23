using QFramework;
using UnityEngine;

namespace ClutterHunt
{
    public abstract class ClutterHuntController : MonoBehaviour, IController
    {
        /// <summary>
        /// Returns the single project-owned QFramework architecture.
        /// </summary>
        public IArchitecture GetArchitecture()
        {
            return ClutterHuntApp.Interface;
        }
    }
}
