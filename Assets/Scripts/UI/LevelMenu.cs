using UnityEngine;
using UnityEngine.UI;

public sealed class LevelMenu : MonoBehaviour
{
    Font font;
    bool loading;

    static Color Tint(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    static Image Tile(Transform parent,string name,float x,float y,float width,float height,string hex)
    {
        var image = new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(parent,false);
        rect.anchoredPosition = new Vector2(x,y);
        rect.sizeDelta = new Vector2(width,height);
        image.color = Tint(hex);
        image.raycastTarget = false;
        return image;
    }

    void Label(Transform parent,string value,float x,float y,float width,int size,string color)
    {
        var text = new GameObject(value,typeof(RectTransform),typeof(Text)).GetComponent<Text>();
        text.rectTransform.SetParent(parent,false);
        text.rectTransform.anchoredPosition = new Vector2(x,y);
        text.rectTransform.sizeDelta = new Vector2(width,size*1.7f);
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Tint(color);
        text.raycastTarget = false;
        text.text = value;
    }

    void Start()
    {
        Time.timeScale = 1;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Label(transform,"PINEWATCH",0,277,900,59,"F3F8F5");
        Label(transform,"ВЫБОР УРОВНЯ",0,211,800,19,"95C9C1");
        Card(0,-281);
        Card(1,281);
        Label(transform,"Нажми на карту или выбери уровень клавишей 1 или 2",0,-304,960,18,"AAC1D1");
    }

    void Card(int id,float x)
    {
        string accent = id == 0 ? "7DE8C1" : "FFC477";
        var image = Tile(transform,"Level "+(id+1),x,-39,524,420,"21354A");
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(1.35f,1.35f,1.35f);
        colors.pressedColor = new Color(.8f,.8f,.8f);
        button.colors = colors;
        button.onClick.AddListener(()=>Play(id));
        Transform panel = image.transform;
        Tile(panel,"Accent",0,207,524,6,accent);
        Label(panel,"0"+(id+1),-207,161,68,24,accent);
        Label(panel,LevelCatalog.Titles[id],22,161,388,30,"FFFFFF");
        var map = Tile(panel,"Preview",0,14,470,216,id==0?"23594D":"804831").transform;
        var points = LevelCatalog.Routes[id];
        for (int i=1;i<points.Length;i++)
        {
            Vector3 a = points[i-1], b = points[i];
            Tile(map,"Road",(a.x+b.x)*11,(a.z+b.z)*9,Mathf.Abs(a.x-b.x)*22+12,
                Mathf.Abs(a.z-b.z)*18+12,id==0?"D6D8AB":"FAC887");
        }
        foreach (var site in LevelCatalog.Sites[id])
            Tile(map,"Pad",site.x*22,site.y*18,9,9,"FFFFFF");
        for (int i=0;i<2;i++)
        {
            var p = points[i==0 ? 0 : points.Length-1];
            Tile(map,"Gate",p.x*22,p.z*18,24,24,"132034");
            Tile(map,"Core",p.x*22,p.z*18,16,16,i==0?"CF87FF":"59CEFF");
        }
        Label(panel,id==0 ? "4 поворота  •  8 волн" : "6 поворотов  •  8 волн",0,-119,440,18,"CEE0EA");
        Tile(panel,"Play",0,-166,470,52,accent);
        Label(panel,"Играть",0,-166,440,21,"122235");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) Play(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Play(1);
    }

    void Play(int id)
    {
        if (loading) return;
        loading = true;
        LevelCatalog.Load(LevelCatalog.Scenes[id]);
    }
}
