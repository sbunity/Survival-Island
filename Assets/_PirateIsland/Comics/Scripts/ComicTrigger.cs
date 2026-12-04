using UnityEngine;

namespace Watermelon
{
    public abstract class ComicTrigger : MonoBehaviour, IWorldElement
    {
        [SerializeField] ComicReference comic;
        [SerializeField, Min(0f)] float delay = 1.5f;

        public int InitialisationOrder => -20;
        public BaseWorldBehavior LinkedWorldBehavior { get; set; }

        public ComicReference Comic => comic;

        private bool isArmed;
        private bool isFiring;
        private bool isDelayElapsed;
        private ComicPlayer loadedComic;
        private TweenCase delayTweenCase;

        public void OnWorldLoaded()
        {
            if (!comic.IsValid || !CanArm())
                return;

            Subscribe();
            isArmed = true;
        }

        public void OnWorldUnloaded()
        {
            Disarm();
            CancelFiring();
        }

        protected abstract bool CanArm();
        protected abstract void Subscribe();
        protected abstract void Unsubscribe();

        protected void Fire()
        {
            Disarm();
            CancelFiring();

            isFiring = true;

            comic.LoadAsync(OnComicLoaded);
            delayTweenCase = Tween.DelayedCall(delay, OnDelayElapsed);
        }

        private void OnComicLoaded(ComicPlayer comicPrefab)
        {
            if (!isFiring)
                return;

            if (comicPrefab == null)
            {
                CancelFiring();
                return;
            }

            loadedComic = comicPrefab;
            TryPlay();
        }

        private void OnDelayElapsed()
        {
            isDelayElapsed = true;
            TryPlay();
        }

        private void TryPlay()
        {
            if (!isDelayElapsed || loadedComic == null)
                return;

            var comicPrefab = loadedComic;
            CancelFiring();

            UIComicCutscene.Play(comicPrefab);
        }

        private void CancelFiring()
        {
            isFiring = false;
            isDelayElapsed = false;
            loadedComic = null;

            delayTweenCase.KillActive();
        }

        private void Disarm()
        {
            if (!isArmed)
                return;

            isArmed = false;
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Disarm();
            CancelFiring();
        }
    }
}
