using UnityEngine;

public sealed class BuildManager : MonoBehaviour
{
    [SerializeField] GameManager game;
    [SerializeField] WaveSpawner waves;
    [SerializeField] Turret[] types;
    [SerializeField] LineRenderer ring;
    public Turret Type(int i) => types[i];
    public Turret Choice { get; private set; }
    public Turret Selected => selected ? selected.Tower : null;
    public string Message { get; private set; }
    Node hovered, selected;
    float expires;
    static readonly Color Idle = new Color32(185,221,199,255);

    public void Configure(GameManager g, WaveSpawner w, Turret[] prefabs, LineRenderer line)
    {
        game = g;
        waves = w;
        types = prefabs;
        ring = line;
    }

    void Start() => Choose(0);

    public void Choose(int index)
    {
        if (!game.Playing) return;
        Clear();
        Choice = types[index];
    }

    public void Clear()
    {
        if (selected) selected.Highlight(Idle);
        selected = null;
        Choice = null;
        Message = null;
    }

    public void Hover(Node node) => hovered = node;
    public void Leave(Node node)
    {
        if (node != selected) node.Highlight(Idle);
        if (hovered == node) hovered = null;
    }

    void Notice(string text)
    {
        Message = text;
        expires = Time.unscaledTime + 1.8f;
    }

    public void Click(Node node)
    {
        if (!game.Playing) return;
        if (node.Tower)
        {
            Clear();
            selected = node;
            return;
        }
        if (!Choice) { Notice("Сначала выбери башню"); return; }
        if (!game.Spend(Choice.Price))
        {
            Notice($"Не хватает {Choice.Price-game.Gold} золота");
            return;
        }
        node.Tower = Instantiate(Choice, node.transform.position, Quaternion.identity, node.transform);
        node.Tower.Place(waves);
        Notice("Башня построена");
    }

    public void Improve()
    {
        if (!Selected || !game.Playing) return;
        if (game.Gold < Selected.UpgradePrice) Notice("Недостаточно золота");
        else Selected.Upgrade(game);
    }

    public void Sell()
    {
        if (!Selected || !game.Playing) return;
        int refund = Selected.Refund;
        game.Credit(refund);
        Selected.gameObject.SetActive(false);
        Destroy(Selected.gameObject);
        selected.Tower = null;
        Clear();
        Notice($"Продано за {refund}");
    }

    void LateUpdate()
    {
        if (Time.unscaledTime > expires) Message = null;
        if (selected) selected.Highlight(Color.yellow);
        if (hovered && hovered != selected)
            hovered.Highlight(Choice && !hovered.Tower && game.Gold < Choice.Price ? Color.red : Color.cyan);

        Node focus = selected ? selected : hovered;
        Turret preview = focus && focus.Tower ? focus.Tower : Choice;
        ring.startColor = ring.endColor = !selected && hovered && !hovered.Tower && Choice && Choice.Price>game.Gold
            ? new Color32(255,87,68,255) : new Color32(104,246,255,255);
        ring.enabled = focus && preview && game.Playing;
        if (!ring.enabled) return;
        for (int i=0; i<ring.positionCount; i++)
        {
            float angle = 2*Mathf.PI*i/ring.positionCount;
            ring.SetPosition(i, focus.transform.position + new Vector3(
                Mathf.Cos(angle)*preview.Range,.06f,Mathf.Sin(angle)*preview.Range));
        }
    }
}
