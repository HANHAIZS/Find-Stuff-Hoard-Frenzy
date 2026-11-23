#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace ClutterHunt
{
    public readonly struct DeveloperNavigationPreparingEvent { }
    public readonly struct DeveloperLevelCompletedEvent
    {
        public readonly long Generation;public DeveloperLevelCompletedEvent(long generation){Generation=generation;}
    }
}
#endif
