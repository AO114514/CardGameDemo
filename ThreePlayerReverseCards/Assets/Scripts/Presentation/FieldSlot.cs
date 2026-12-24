using UnityEngine;

namespace ReverseCards.Presentation
{
    [RequireComponent(typeof(CardView))]
    public sealed class FieldSlot : MonoBehaviour
    {
        public CardView CardView => GetComponent<CardView>();
    }
}
