using UnityEngine;
using UnityEngine.SceneManagement;

// Генератор сцен и мини-карты используют одни и те же координаты.
public static class LevelCatalog
{
    public const string Menu = "MainMenu";
    public static readonly string[] Scenes = { "GameScene", "Canyon", "Glacier" };
    public static readonly string[] Titles = { "Сосновый бор", "Янтарный каньон", "Ледяной перевал" };

    public static readonly Vector3[][] Routes = {
        new[] {
            new Vector3(-9,.55f,-3), new Vector3(-4,.55f,-3),
            new Vector3(-4,.55f,3), new Vector3(3,.55f,3),
            new Vector3(3,.55f,-2), new Vector3(9,.55f,-2)
        },
        new[] {
            new Vector3(-9,.55f,3), new Vector3(-6,.55f,3),
            new Vector3(-6,.55f,-3), new Vector3(-1,.55f,-3),
            new Vector3(-1,.55f,3), new Vector3(5,.55f,3),
            new Vector3(5,.55f,-3), new Vector3(9,.55f,-3)
        },
        new[] {
            new Vector3(-9,.55f,-3), new Vector3(-6,.55f,-3),
            new Vector3(-6,.55f,3), new Vector3(-2,.55f,3),
            new Vector3(-2,.55f,-3), new Vector3(2,.55f,-3),
            new Vector3(2,.55f,3), new Vector3(6,.55f,3),
            new Vector3(6,.55f,-3), new Vector3(9,.55f,-3)
        }
    };

    public static readonly Vector2[][] Sites = {
        new[] {
            new Vector2(-7,-1),new Vector2(-5.9f,-4.65f),
            new Vector2(-5.9f,1.6f),new Vector2(-2.1f,-1.7f),new Vector2(-2.1f,1.1f),
            new Vector2(-.3f,4.7f),new Vector2(1.1f,.9f),new Vector2(1.1f,-2.7f),
            new Vector2(4.9f,2),new Vector2(4.9f,-.2f),new Vector2(5,-3.9f),new Vector2(7.5f,0)
        },
        new[] {
            new Vector2(-8,1),new Vector2(-8,-2),new Vector2(-3.5f,1.6f),
            new Vector2(-3.5f,-1.1f),new Vector2(-3.6f,-4.7f),new Vector2(-3.5f,4),
            new Vector2(2,1.1f),new Vector2(2,-1.2f),new Vector2(2,4.7f),
            new Vector2(7,-1.1f),new Vector2(7,1.6f),new Vector2(6.6f,-4.7f)
        },
        new[] {
            new Vector2(-8,-1),new Vector2(-8,2),new Vector2(-4,1.3f),new Vector2(-4,-1.3f),
            new Vector2(-4,-4.5f),new Vector2(0,4.5f),new Vector2(0,-1.3f),new Vector2(0,1.3f),
            new Vector2(4,1.3f),new Vector2(4,-1.3f),new Vector2(8,2),new Vector2(8,-1)
        }
    };

    public static int Current => Mathf.Max(0,System.Array.IndexOf(Scenes,SceneManager.GetActiveScene().name));

    public static void Load(string scene)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}
