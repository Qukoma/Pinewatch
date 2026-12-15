using UnityEngine;
using UnityEngine.UI;

public sealed class BattleFeedback : MonoBehaviour
{
    GameManager game;
    WaveSpawner waves;
    AudioSource source;
    AudioClip hit, ice, start, win, loss, build;
    int lives, wave, gold;
    bool frozen, finished;
    Image tint;
    RectTransform[] flakes=new RectTransform[90];
    float flash;

    static AudioClip Chime(params float[] notes)
    {
        const int rate=24000, step=3000;
        var samples=new float[step*(notes.Length+2)];
        for(int i=0;i<notes.Length;i++)
            for(int j=0;j<3*step;j++)
            {
                float t=(float)j/rate;
                float phase=2*Mathf.PI*t*notes[i];
                float volume=Mathf.Min(1,t*120)*Mathf.Exp(-16*t);
                samples[i*step+j]+=.22f*volume*(Mathf.Sin(phase)+.22f*Mathf.Sin(phase*2));
            }
        var clip=AudioClip.Create("Cue",samples.Length,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }

    public void Init(GameManager g,WaveSpawner w)
    {
        game=g;
        waves=w;
        lives=g.Lives;
        gold=g.Gold;
        source=gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;
        hit=Chime(196,123);
        ice=Chime(660,988,1320);
        start=Chime(294,440);
        win=Chime(392,494,587,784);
        loss=Chime(294,233,196,147);
        build=Chime(523);
        tint=new GameObject("Weather",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        tint.transform.SetParent(transform,false);
        tint.transform.SetAsFirstSibling();
        tint.rectTransform.sizeDelta=new Vector2(2600,1600);
        tint.raycastTarget=false;
        tint.color=Color.clear;
        for(int i=0;i<flakes.Length;i++)
        {
            var dot=new GameObject("Snow",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            dot.transform.SetParent(tint.transform,false);
            dot.raycastTarget=false;
            dot.color=new Color(.91f,1,1,.48f+.1f*(i%4));
            flakes[i]=dot.rectTransform;
            flakes[i].sizeDelta=new Vector2(2+i%3,4+i%6);
            flakes[i].localRotation=Quaternion.Euler(0,0,38);
        }
        tint.gameObject.SetActive(false);
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.M)) AudioListener.pause=!AudioListener.pause;
        if(game.Finished && !finished) {
            finished=true;
            source.PlayOneShot(game.Won ? win : loss);
        }
        if(lives>game.Lives) {
            flash=.3f;
            if(!finished) source.PlayOneShot(hit);
        }
        if(game.Gold<gold) source.PlayOneShot(build,.6f);
        if(waves.CurrentWave>wave) source.PlayOneShot(start);
        if(!frozen && waves.Storm>0) source.PlayOneShot(ice);
        wave=waves.CurrentWave;
        lives=game.Lives;
        gold=game.Gold;
        frozen=waves.Storm>0;
        flash=Mathf.Max(0,flash-Time.deltaTime);
        tint.gameObject.SetActive((frozen || flash>0) && !finished);
        tint.color=frozen ? new Color(.36f,.81f,1,.16f) : new Color(1,.14f,.08f,flash);
        if(!tint.gameObject.activeSelf) return;
        for(int i=0;i<flakes.Length;i++)
        {
            if(flakes[i].gameObject.activeSelf!=frozen) flakes[i].gameObject.SetActive(frozen);
            if(!frozen) continue;
            float offset=Time.time*(240+40*(i%5));
            flakes[i].anchoredPosition=new Vector2(Mathf.Repeat(i*371+offset*.8f,1280)-640,
                360-Mathf.Repeat(i*137+offset,720));
        }
    }

    void OnDestroy()
    {
        foreach(var clip in new[]{hit,ice,start,win,loss,build}) if(clip) Destroy(clip);
    }
}
