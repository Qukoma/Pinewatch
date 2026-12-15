using UnityEngine;
using UnityEngine.EventSystems;

public sealed class Node : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] BuildManager manager;
    [SerializeField] Renderer rim;
    public Turret Tower { get; set; }
    public void Configure(BuildManager owner, Renderer edge) { manager = owner; rim = edge; }
    public void Highlight(Color color) { rim.material.color = color; }
    public void OnPointerEnter(PointerEventData data) => manager.Hover(this);
    public void OnPointerExit(PointerEventData data) => manager.Leave(this);
    public void OnPointerClick(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) manager.Click(this);
    }
}
