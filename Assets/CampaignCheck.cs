#if PINEWATCH_TEST
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class CampaignCheck : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod]
    static void Boot()
    {
        var go = new GameObject("QA");
        DontDestroyOnLoad(go);
        go.AddComponent<CampaignCheck>();
    }

    void Check(bool ok,string message)
    {
        if (!ok) { Application.Quit(2); throw new System.Exception("FAIL "+message); }
    }

    void Press(string label)
    {
        var button = FindObjectsOfType<Button>().FirstOrDefault(b=>b.name==label);
        Check(button && button.IsInteractable(),label);
        button.onClick.Invoke();
    }

    IEnumerator Photo(string name)
    {
        yield return new WaitForEndOfFrame();
        var tex = new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
        System.IO.File.WriteAllBytes(Application.dataPath+"/../../"+name+".png",tex.EncodeToPNG());
        Destroy(tex);
    }

    void Update()
    {
        if(Time.realtimeSinceStartup>180) Application.Quit(3);
    }

    IEnumerator Start()
    {
        QualitySettings.vSyncCount=0;
        Time.captureDeltaTime=1f/30;
        yield return null;
        yield return Photo("Menu");
        Press("Difficulty");
        Check(GameManager.Veteran, "enable veteran");
        yield return Photo("VeteranMenu");
        Press("Difficulty");
        Check(!GameManager.Veteran, "restore normal difficulty");
        Press("Level 2");
        yield return null;
        yield return null;
        Press("Пауза");
        yield return null;
        Press("Выбор уровня");
        yield return null;
        yield return null;
        Press("Level 1");
        yield return null;
        yield return null;
        var g=FindObjectOfType<GameManager>();
        var build=FindObjectOfType<BuildManager>();
        var nodes=FindObjectsOfType<Node>();
        build.Choose(0);
        build.Click(nodes[0]);
        build.Click(nodes[0]);
        build.Sell();
        Check(g.Gold==159 && !nodes[0].Tower,"refund");
        build.Choose(1);
        build.Click(nodes[1]);
        build.Click(nodes[2]);
        Check(g.Gold==49 && !nodes[2].Tower,"insufficient funds");
        build.Click(nodes[1]);
        build.Sell();
        Press("x1");
        Press("Старт");
        Press("Пауза");
        yield return null;
        yield return null;
        Check(FindObjectOfType<WaveSpawner>().CurrentWave==0,"queued wave during pause");
        Press("Продолжить");
        yield return null;
        yield return null;
        Press("Пауза");
        yield return null;
        Check(g.Paused && Time.timeScale==0,"pause");
        Press("Продолжить");
        Check(Time.timeScale==2,"resume");
        while(!g.Finished) yield return null;
        Check(!g.Won && g.Lives==0,"defeat");
        Debug.Log("PASS menu, economy, pause, speed, automatic waves, defeat");
        yield return null;
        Press("Заново");
        for(int run=0;run<6;run++)
        {
            yield return null;
            yield return null;
            int map=run%3;
            if(run==3) {
                Press("Difficulty");
                Check(GameManager.Veteran && GameManager.Best(0)==0 && GameManager.Best(1)==0 && GameManager.Best(2)==0,"separate records");
                Press("Level 1");
                yield return null;
                yield return null;
            }
            g=FindObjectOfType<GameManager>();
            build=FindObjectOfType<BuildManager>();
            var w=FindObjectOfType<WaveSpawner>();
            Check(g.Gold==180 && g.Lives==10 && w.TotalWaves==(map==2?10:8) && LevelCatalog.Current==map,"reset");
            nodes=FindObjectsOfType<Node>().OrderBy(n=>int.Parse(n.name.Substring(5))).ToArray();
            Check(nodes.Length==12,"sites");
            foreach(var node in nodes)
            {
                var hits=new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){
                    position=Camera.main.WorldToScreenPoint(node.transform.position)},hits);
                Check(hits.Count>0 && hits[0].gameObject==node.gameObject,"blocked "+node.name+" map "+map);
            }
            if(map==0) {
                var trees=GameObject.Find("Map/Decor").transform.Cast<Transform>().Where(t=>t.name=="Tree").ToArray();
                Check(trees.Length==Landscape.Pines.Length,"pine count");
                foreach(var a in trees) foreach(var b in trees)
                    if(a!=b) Check(Mathf.Abs(a.position.x-b.position.x)>1.6f || Mathf.Abs(a.position.z-b.position.z)>3,"pine overlap");
            }
            Debug.Log("PASS sites "+map);
            int[] order=map==0 ? new[]{3,6,4,0,9,7,2,8,1,5,10,11} : new[]{3,2,6,7,0,1,4,5,8,9,10,11};
            int[] kinds={0,1,2,0,0,1,0,0,0,0,0,0};
            if(map==2) {
                order=new[]{3,2,6,7,8,9,0,1,4,5,10,11};
                kinds=new[]{0,1,2,0,0,0,0,0,0,0,0,0};
            }
            bool frost=false, storm=false;
            Debug.Log("Veteran "+GameManager.Veteran);
            int last=-1;
            while(!g.Finished)
            {
                if(w.Waiting && last!=w.CurrentWave)
                {
                    last=w.CurrentWave;
                    Debug.Log($"Map {map} wave {last+1} gold {g.Gold} lives {g.Lives} kills {g.Kills}");
                    for(int i=0;i<order.Length;i++)
                    {
                        var n=nodes[order[i]];
                        if(!n.Tower){
                            if(build.Type(kinds[i]).Price>g.Gold) break;
                            build.Choose(kinds[i]);
                            build.Click(n);
                        }
                        if(i<2 && last==0) continue;
                        build.Click(n);
                        while(n.Tower.Level<3 && g.Gold>=n.Tower.UpgradePrice) {
                            int next=n.Tower.Level+1, balance=g.Gold-n.Tower.UpgradePrice;
                            int expectedDamage = n.Tower.NextDamage;
                            float expectedRange = n.Tower.NextRange;
                            build.Improve();
                            Check(n.Tower.Damage == expectedDamage && Mathf.Approximately(n.Tower.Range, expectedRange),
                                "upgrade preview");
                            Check(n.Tower.Level==next && g.Gold==balance,"upgrade");
                        }
                        build.Clear();
                        if(n.Tower.Level<3) break;
                    }
                    w.Launch();
                }
                if(map==2 && last==9) {
                    foreach(int site in order) {
                        var pad=nodes[site];
                        if(!pad.Tower && g.Gold>=build.Type(0).Price) {
                            build.Choose(0);
                            build.Click(pad);
                        }
                        if(!pad.Tower || pad.Tower.Level==3) continue;
                        if(g.Gold>=pad.Tower.UpgradePrice) {
                            build.Click(pad);
                            build.Improve();
                            build.Clear();
                        }
                        break;
                    }
                }
                if(w.Ready && w.Active.Count>=3 && (last>=3 || !storm)) {
                    var unit=w.Active.First(u=>u && u.Alive);
                    var pos=unit.transform.position;
                    w.Blizzard();
                    Check(Mathf.Abs(w.Storm - 3f) < 0.001f && Mathf.Abs(w.Recharge - 30f) < 0.001f,
                        "storm timers");
                    Check(!w.Ready && w.Storm>0,"storm cooldown");
                    yield return null;
                    Check(!unit || Vector3.Distance(pos,unit.transform.position)<.001f,"stop");
                    storm=true;
                }
                if(last==5 && w.Active.Count>=3) {
                    yield return Photo("Map"+run);
                    last=50;
                }
                if(!frost && w.Storm<=0 && last>=4) foreach(var enemy in w.Active)
                    if(enemy && enemy.GetComponent<Renderer>().HasPropertyBlock() && w.Recharge<26) frost=true;
                yield return null;
            }
            Debug.Log($"Result {map} won {g.Won} lives {g.Lives} kills {g.Kills} frost {frost}");
            Check(storm && GameManager.Best(map)==g.Lives && g.Won && w.CurrentWave==w.TotalWaves && frost && nodes[order[0]].Tower.Level==3,"campaign "+map);
            yield return null;
            if(run==5) yield return Photo("Victory");
            Press(map<2?"Следующий уровень":"Выбор уровня");
        }
        yield return null;
        yield return null;
        Check(FindObjectOfType<LevelMenu>(),"return");
        yield return Photo("Records");
        Debug.Log("PASS CAMPAIGN");
        Press("Exit");
        yield return new WaitForSecondsRealtime(2);
        Check(false,"Exit did not close the game");
    }
}
#endif
