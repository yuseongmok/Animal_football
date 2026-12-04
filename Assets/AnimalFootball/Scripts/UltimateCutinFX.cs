using UnityEngine;
namespace AnimalFootball
{
    public sealed class UltimateCutinFX : MonoBehaviour
    {
        ArenaUI ui; ArenaController arena; ApprovedGoatCutin[] cutins; float started;
        void Awake()
        {
            ui=GetComponentInParent<ArenaUI>();arena=FindFirstObjectByType<ArenaController>();
            cutins=new[]{new ApprovedGoatCutin(ui),new ApprovedGoatCutin(ui,true),new ApprovedGoatCutin(ui,false,true),new ApprovedGoatCutin(ui,false,false,true),new ApprovedGoatCutin(ui,false,false,false,true),new ApprovedGoatCutin(ui,false,false,false,false,true),new ApprovedGoatCutin(ui,false,false,false,false,false,true),new ApprovedGoatCutin(ui,false,false,false,false,false,false,true),new ApprovedGoatCutin(ui,false,false,false,false,false,false,false,true),new ApprovedGoatCutin(ui,false,false,false,false,false,false,false,false,true),new ApprovedGoatCutin(ui,false,false,false,false,false,false,false,false,false,true),new ApprovedGoatCutin(ui,unicorn:true),new ApprovedGoatCutin(ui,rudolph:true)};
        }
        void OnEnable(){started=Time.unscaledTime;UISound.Play(false);}
        void LateUpdate()
        {
            if(ui==null)return;
            int animal=System.Array.IndexOf(ui.cutinSprites,ui.cutinPortrait.sprite);if(animal<0||animal>=cutins.Length)animal=0;
            float elapsed=Time.unscaledTime-started,remaining=arena!=null&&arena.Match!=null?arena.Match.freeze:Mathf.Max(0,.7f-elapsed);
            for(int i=0;i<cutins.Length;i++)if(i!=animal)cutins[i].Hide();
            cutins[animal].Render(true,elapsed,remaining);
        }
    }
}
