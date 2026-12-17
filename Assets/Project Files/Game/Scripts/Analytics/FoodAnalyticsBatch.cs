#if MODULE_ANALYTICS
using UnityEngine;

namespace Watermelon
{
    public sealed class FoodAnalyticsBatch
    {
        private const float BATCH_WINDOW = 10f;

        private CurrencyType food;
        private int count;
        private int energy;
        private float batchStartTime;

        public void Add(CurrencyType foodType, int restoredEnergy)
        {
            var now = Time.realtimeSinceStartup;

            if (count > 0 && (foodType != food || now - batchStartTime > BATCH_WINDOW))
                Flush();

            if (count == 0)
            {
                food = foodType;
                batchStartTime = now;
            }

            count++;
            energy += restoredEnergy;
        }

        public void Flush()
        {
            if (count == 0)
                return;

            Analytics.Event(GameTelemetryEvents.FoodConsumed)
                .Add("food", food)
                .Add("count", count)
                .Add("energy", energy)
                .Add("energy_after", Mathf.RoundToInt(EnergyController.EnergyPoints))
                .Send();

            count = 0;
            energy = 0;
        }
    }
}
#endif
