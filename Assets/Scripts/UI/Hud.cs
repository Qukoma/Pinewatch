using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Интерфейс строится один раз при загрузке сцены. Координаты отсчитываются от центра.
public sealed class Hud : MonoBehaviour
{
    [SerializeField] GameManager game;
    [SerializeField] WaveSpawner waves;
    [SerializeField] BuildManager build;
    Font font;
    Text gold, lives, wave, tip, summary, title, result;
    Button storm;
    Button first, second, third, launch, speed, upgrade, sell, close, resume, restart, nextLevel, menu;
    GameObject overlay;
    static readonly Color Ink = new Color32(19,31,47,251);
    static readonly Color Blue = new Color32(44,72,98,255);
    static readonly Color Teal = new Color32(10,116,106,255);
    static readonly Color Amber = new Color32(255,209,94,255);

    public void Configure(GameManager g, WaveSpawner w, BuildManager b)
    {
        game = g;
        waves = w;
        build = b;
    }

    RectTransform Box(Transform parent, string label, float x,float y,float width,float height)
    {
        var rect = new GameObject(label,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.sizeDelta = new Vector2(width,height);
        rect.anchoredPosition = new Vector2(x,y);
        return rect;
    }

    Image Panel(Transform parent,string label,float x,float y,float width,float height,Color color)
    {
        Image image = Box(parent,label,x,y,width,height).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    Text Label(Transform parent,string value,float x,float y,float width,int size,Color color)
    {
        var text = Box(parent,"Text",x,y,width,size*2).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    Button ActionButton(Transform parent,string caption,float x,float y,float width,UnityAction action)
    {
        var image = Panel(parent,caption,x,y,width,54,Blue);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation {mode=Navigation.Mode.None};
        button.onClick.AddListener(action);
        Label(image.transform,caption,0,0,width-6,19,Color.white);
        return button;
    }

    static void Caption(Button button,string value) => button.GetComponentInChildren<Text>(true).text = value;

    static void StyleShopButton(Button button, Color32 color)
    {
        button.image.color = color;
        button.GetComponentInChildren<Text>().color = new Color32(10,24,42,255);
        var outline = button.gameObject.AddComponent<Outline>();
        outline.effectColor = Color.white;
        outline.effectDistance = new Vector2(3,3);
        outline.enabled = false;
    }

    void Start()
    {
        gameObject.AddComponent<BattleFeedback>().Init(game,waves);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var top = Panel(transform,"Resources",0,0,2400,78,Ink).rectTransform;
        top.anchorMin = top.anchorMax = new Vector2(.5f,1);
        top.anchoredPosition = new Vector2(0,-39);
        Label(top,LevelCatalog.Titles[LevelCatalog.Current],-520,0,224,20,new Color32(105,235,192,255));
        gold = Label(top,"",-314,0,178,21,Amber);
        lives = Label(top,"",-157,0,123,21,new Color32(255,145,139,255));
        wave = Label(top,"",-3,0,178,21,Color.white);
        storm = ActionButton(top,"Метель",211,0,222,waves.Blizzard);
        speed = ActionButton(top,"x1",385,0,90,game.Speed);
        ActionButton(top,"Пауза",530,0,160,game.TogglePause);

        var bottom = Panel(transform,"Build",0,0,2400,110,Ink).rectTransform;
        bottom.anchorMin = bottom.anchorMax = new Vector2(.5f,0);
        bottom.anchoredPosition = new Vector2(0,55);
        first = ActionButton(bottom,"", -531,-14,162,()=>build.Choose(0));
        second = ActionButton(bottom,"",-356,-14,172,()=>build.Choose(1));
        third = ActionButton(bottom,"",-182,-14,160,()=>build.Choose(2));
        StyleShopButton(first, new Color32(54,230,218,255));
        StyleShopButton(second, new Color32(255,163,67,255));
        StyleShopButton(third, new Color32(99,156,255,255));
        upgrade = ActionButton(bottom,"",-507,-14,214,build.Improve);
        sell = ActionButton(bottom,"",-276,-14,220,build.Sell);
        close = ActionButton(bottom,"X",-124,-14,56,build.Clear);
        tip = Label(bottom,"",0,32,1220,18,Amber);
        summary = Label(bottom,"",115,-14,410,17,Color.white);
        launch = ActionButton(bottom,"Старт",471,-14,280,waves.Launch);
        launch.image.color = Teal;

        overlay = Panel(transform,"Overlay",0,0,5000,5000,new Color32(10,20,33,195)).gameObject;
        var card = Panel(overlay.transform,"Result",0,0,820,320,Ink).transform;
        title = Label(card,"",0,90,580,40,Amber);
        result = Label(card,"",0,19,580,22,Color.white);
        resume = ActionButton(card,"Продолжить",-264,-84,238,game.TogglePause);
        restart = ActionButton(card,"Заново",0,-84,238,game.Restart);
        menu = ActionButton(card,"Выбор уровня",264,-84,238,()=>LevelCatalog.Load(LevelCatalog.Menu));
        nextLevel = ActionButton(card,"Следующий уровень",-264,-84,238,()=>LevelCatalog.Load(LevelCatalog.Scenes[LevelCatalog.Current+1]));
        nextLevel.image.color = Teal;
        overlay.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) game.TogglePause();
        if (!game.Playing) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) build.Choose(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) build.Choose(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) build.Choose(2);
        if (Input.GetMouseButtonDown(1)) build.Clear();
        if (Input.GetKeyDown(KeyCode.F)) waves.Blizzard();
        if (Input.GetKeyDown(KeyCode.Space)) waves.Launch();
    }

    void LateUpdate()
    {
        gold.text = $"Золото  {game.Gold}";
        lives.text = $"База  {game.Lives}";
        wave.text = $"Волна  {waves.CurrentWave} / {waves.TotalWaves}";
        UpdateStormButton();
        Caption(speed, game.Fast ? "x2" : "x1");
        overlay.SetActive(!game.Playing);
        if (!game.Playing)
        {
            UpdateOverlay();
            return;
        }

        UpdateShop();
        tip.text = (GameManager.Veteran ? "ВЕТЕРАН    /    " : "") + GetTip();
        launch.interactable = waves.Waiting;
        Caption(launch, !waves.Waiting ? "Волна идёт" : waves.CurrentWave == 0 ? "Начать волну" :
            $"Запустить сейчас   {Mathf.CeilToInt(waves.Seconds)} с");
    }

    void UpdateStormButton()
    {
        storm.interactable = waves.Ready;
        storm.image.color = waves.Storm > 0 ? Teal : waves.Ready ? new Color32(47,104,197,255) : Blue;
        if (waves.Storm > 0)
            Caption(storm, $"Метель  {waves.Storm:0.0} с");
        else if (waves.Recharge > 0)
            Caption(storm, $"Зарядка  {Mathf.CeilToInt(waves.Recharge)} с");
        else
            Caption(storm, $"F   Метель  •  {WaveSpawner.StormDuration} с");
    }

    void UpdateOverlay()
    {
        if (game.Paused)
        {
            title.text = "Пауза";
            result.text = AudioListener.pause ? "M   •   Включить звук" : "M   •   Выключить звук";
        }
        else if (game.Won)
        {
            title.text = "База защищена!";
            result.text = $"База  {game.Lives}/10     •     Рекорд  {GameManager.Best(LevelCatalog.Current)}/10";
        }
        else
        {
            title.text = "База разрушена";
            result.text = $"Волна {waves.CurrentWave} из {waves.TotalWaves}    •    Уничтожено {game.Kills}";
        }

        bool canAdvance = game.Won && LevelCatalog.Current + 1 < LevelCatalog.Scenes.Length;
        resume.gameObject.SetActive(game.Paused);
        nextLevel.gameObject.SetActive(canAdvance);
        bool threeButtons = game.Paused || canAdvance;
        restart.GetComponent<RectTransform>().anchoredPosition = new Vector2(threeButtons ? 0 : -132, -84);
        menu.GetComponent<RectTransform>().anchoredPosition = new Vector2(threeButtons ? 264 : 132, -84);
    }

    void UpdateShop()
    {
        Turret t = build.Selected;
        first.gameObject.SetActive(!t);
        second.gameObject.SetActive(!t);
        third.gameObject.SetActive(!t);
        upgrade.gameObject.SetActive(t);
        sell.gameObject.SetActive(t);
        close.gameObject.SetActive(t);
        if (t)
        {
            upgrade.interactable = t.Level < 3 && game.Gold >= t.UpgradePrice;
            Caption(upgrade,t.Level == 3 ? "Макс. уровень" : $"Улучшить  {t.UpgradePrice}");
            Caption(sell,$"Продать  +{t.Refund}");
            summary.text = t.FrostLevel > 0
                ? $"Иней  •  Ур. {t.Level}  •  Урон {t.Damage}  •  Холод {Enemy.SlowPercent(t.FrostLevel)}%"
                : $"{t.Title}  •  Ур. {t.Level}  •  Урон {t.Damage}  •  Радиус {t.Range:0.0}";
        }
        else
        {
            Caption(first,$"1   {build.Type(0).Title}   {build.Type(0).Price}");
            Caption(second,$"2   {build.Type(1).Title}   {build.Type(1).Price}");
            Caption(third,$"3   {build.Type(2).Title}   {build.Type(2).Price}");
            first.GetComponent<Outline>().enabled = build.Choice == build.Type(0);
            second.GetComponent<Outline>().enabled = build.Choice == build.Type(1);
            third.GetComponent<Outline>().enabled = build.Choice == build.Type(2);
            summary.text = !build.Choice ? "Выбери башню" :
                build.Choice.FrostLevel > 0 ? $"Замедление группы на {Enemy.SlowPercent(1)}% • 1,6 с" :
                build.Choice.Splash > 0 ? "Взрыв • урон по площади" : "Быстрая атака • одна цель";
        }
    }

    string GetTip()
    {
        if (build.Message != null) return build.Message;
        Turret tower = build.Selected;
        if (tower)
        {
            if (tower.Level == 3) return "Максимальный уровень   •   Продажа вернёт 70% затрат";
            string preview = $"После улучшения    •    Урон {tower.Damage} → {tower.NextDamage}    •    Радиус {tower.Range:0.0} → {tower.NextRange:0.0}";
            if (tower.FrostLevel > 0)
                preview += $"    •    Замедление {Enemy.SlowPercent(tower.Level + 1)}%";
            return preview;
        }
        if (waves.Waiting)
            return $"Следующая волна  •  {waves.Upcoming.enemyPrefab.Title} × {waves.Upcoming.enemyCount}     •     Выбери площадку с плюсом";
        if (waves.Ready)
            return $"F   •   Заморозить всех врагов на {WaveSpawner.StormDuration} секунды   /   Перезарядка {WaveSpawner.StormCooldown} секунд";
        return "Нажми на башню для улучшения или продажи   •   ПКМ снимает выбор";
    }
}
