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

    Text Label(Transform parent,string value,float x,float y,float width,int size,string color)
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
        return text;
    }

    readonly Text[] records=new Text[LevelCatalog.Scenes.Length];
    Text mode, difficultyHint;

    void ToggleDifficulty()
    {
        if (loading) return;
        GameManager.Veteran = !GameManager.Veteran;
        Refresh();
    }

    void Refresh()
    {
        mode.text = GameManager.Veteran ? "Ветеран   [ D ]" : "Обычный   [ D ]";
        difficultyHint.text = GameManager.Veteran
            ? "У врагов на 25% больше здоровья"
            : "В режиме «Ветеран» у врагов на 25% больше здоровья";
        for(int i=0;i<records.Length;i++) {
            int best=GameManager.Best(i);
            records[i].text=best==0 ? (i==2?"10 волн":"8 волн") :
                (best==10 ? "Идеальная защита" : "Лучший результат")+"   •   "+best+" / 10";
        }
    }

    void Start()
    {
        Time.timeScale = 1;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Label(transform,"PINEWATCH",0,277,900,59,"F3F8F5");
        Label(transform,"ВЫБОР УРОВНЯ",0,211,800,19,"95C9C1");
        Card(0,-410);
        Card(1,0);
        Card(2,410);
        var toggle=Tile(transform,"Difficulty",-121,-303,524,76,"23435A");
        toggle.raycastTarget=true;
        var button=toggle.gameObject.AddComponent<Button>();
        button.targetGraphic=toggle;
        mode=Label(toggle.transform,"",0,14,500,21,"BAF6E6");
        difficultyHint=Label(toggle.transform,"",0,-14,510,16,"CEE0EA");
        button.onClick.AddListener(ToggleDifficulty);
        var exit=Tile(transform,"Exit",274,-303,218,76,"633747");
        exit.raycastTarget=true;
        var quit=exit.gameObject.AddComponent<Button>();
        quit.targetGraphic=exit;
        Label(exit.transform,"Выйти из игры",0,0,214,20,"FFE1DF");
        quit.onClick.AddListener(Quit);
        Refresh();
    }

    void Quit()
    {
        if(loading) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }

    void Card(int id,float x)
    {
        string accent = id == 0 ? "7DE8C1" : id==2 ? "85D6FF" : "FFC477";
        var image = Tile(transform,"Level "+(id+1),x,-39,388,420,"21354A");
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(1.35f,1.35f,1.35f);
        colors.pressedColor = new Color(.8f,.8f,.8f);
        button.colors = colors;
        button.onClick.AddListener(()=>Play(id));
        Transform panel = image.transform;
        Tile(panel,"Accent",0,207,388,6,accent);
        Label(panel,"0"+(id+1),-154,161,56,22,accent);
        Label(panel,LevelCatalog.Titles[id],23,161,307,26,"FFFFFF");
        var map = Tile(panel,"Preview",0,14,346,216,id==2?"365881":id==0?"23594D":"804831").transform;
        var points = LevelCatalog.Routes[id];
        for (int i=1;i<points.Length;i++)
        {
            Vector3 a = points[i-1], b = points[i];
            Tile(map,"Road",(a.x+b.x)*8,(a.z+b.z)*9,Mathf.Abs(a.x-b.x)*16+12,
                Mathf.Abs(a.z-b.z)*18+12,id==2?"ABEAFF":id==0?"D6D8AB":"FAC887");
        }
        foreach (var site in LevelCatalog.Sites[id])
            Tile(map,"Pad",site.x*16,site.y*18,9,9,"FFFFFF");
        for (int i=0;i<2;i++)
        {
            var p = points[i==0 ? 0 : points.Length-1];
            Tile(map,"Gate",p.x*16,p.z*18,24,24,"132034");
            Tile(map,"Core",p.x*16,p.z*18,16,16,i==0?"CF87FF":"59CEFF");
        }
        records[id]=Label(panel,"",0,-119,368,17,"CEE0EA");
        Tile(panel,"Play",0,-166,346,52,accent);
        Label(panel,"Играть   [ "+(id+1)+" ]",0,-166,340,21,"122235");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.D)) ToggleDifficulty();
        if (Input.GetKeyDown(KeyCode.Alpha1)) Play(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Play(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) Play(2);
    }

    void Play(int id)
    {
        if (loading) return;
        loading = true;
        LevelCatalog.Load(LevelCatalog.Scenes[id]);
    }
}
