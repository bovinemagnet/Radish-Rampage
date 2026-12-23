using UnityEngine;

namespace RadishRampage
{
    /// <summary>Whatever is moving Radish in this scene. The camera and her body only need this much.</summary>
    public abstract class RabbitSource : MonoBehaviour
    {
        public abstract ref readonly RabbitState State { get; }
        public abstract float WalkSpeed { get; }
        /// <summary>Which of the content's bunnies to draw.</summary>
        public virtual int Bunny => 0;

        /// <summary>Seconds that passed for Radish this frame: 0 while a card or menu is open.</summary>
        public virtual float DeltaTime => Time.deltaTime;
        public virtual bool IsLoafing => false;
        public virtual bool IsGrazing => false;
        public virtual bool IsFlopped => false;
        /// <summary>True just after a hit, while nothing can hurt her.</summary>
        public virtual bool IsWobbling => false;

        /// <summary>Returns what has happened since the last call.</summary>
        public abstract RabbitEvents TakeEvents();
    }
}
