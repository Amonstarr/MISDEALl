using System;
using ThePerfectLoser.Core;

namespace ThePerfectLoser.Cards
{
    /// <summary>
    /// Runtime instance of a card dealt to a participant for a single stage.
    /// </summary>
    [Serializable]
    public class CardInstance
    {
        public CardData Data { get; }
        public string InstanceId { get; }
        public SeatId Owner { get; }

        // Round-scoped runtime resolution data (reset before/after round resolution)
        public CardData CopiedCard { get; set; }
        public int WorkingPower { get; set; }
        public CardEffectType EffectiveEffect { get; set; }

        public CardInstance(CardData data, SeatId owner, string instanceId = null)
        {
            Data = data;
            Owner = owner;
            InstanceId = string.IsNullOrEmpty(instanceId) ? Guid.NewGuid().ToString("N") : instanceId;
            ResetRoundRuntimeState();
        }

        public void ResetRoundRuntimeState()
        {
            CopiedCard = null;
            WorkingPower = Data != null ? Data.BasePower : 0;
            EffectiveEffect = Data != null ? Data.EffectType : CardEffectType.None;
        }
    }
}
