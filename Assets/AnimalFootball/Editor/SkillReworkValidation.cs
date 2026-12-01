using System;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public static class SkillReworkValidation
    {
        static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        static void Step(ArenaSimulation s,int n){for(int i=0;i<n;i++)s.Tick(.02f);}
        static ArenaSimulation Setup(AnimalKind animal){var s=new ArenaSimulation(animal,AnimalKind.Giraffe);s.State.players[0].x=400;s.State.players[1].x=500;s.State.ball.y=100;return s;}
        static void Ult(ArenaSimulation s){s.State.players[0].energy=100;Check(s.Action(0,"ult"),"ultimate activation");Step(s,36);}
        public static void Build(){Verify();ArenaSceneBuilder.BuildWeb();}
        public static void Verify()
        {
            foreach(var animal in new[]{AnimalKind.Goat,AnimalKind.Giraffe}){var s=Setup(animal);s.Action(0,"skill");Step(s,3);Check(s.State.players[1].tumble>0&&s.State.players[1].vx>0,"normal skill tumble");}
            foreach(int sign in new[]{-1,1}){var s=Setup(AnimalKind.Goat);var a=s.State.players[0];var b=s.State.players[1];a.x=700;a.fx=sign*.2f;a.fy=.98f;b.x=a.x+sign*100;Ult(s);Step(s,4);Check(a.fy==0&&b.carriedBy==a.id,"horizontal capture");Step(s,50);Check(string.IsNullOrEmpty(b.carriedBy)&&Mathf.Abs(b.x-(sign>0?1296:104))<.01f&&a.y==380,"carry to wall");}
            foreach(AnimalKind animal in Enum.GetValues(typeof(AnimalKind))){var s=Setup(animal);var a=s.State.players[0];var b=s.State.players[1];b.y=650;s.State.ball.x=a.x;s.State.ball.y=a.y;Ult(s);b.x=a.x+80;b.y=a.y;b.fx=-1;var mode=a.mode;Check(s.Action(1,"skill"),"attacker ready");Check(a.stun==0&&a.vx==0&&a.vy==0&&a.mode==mode,"ultimate immunity "+animal);if(animal==AnimalKind.Rabbit)Check(s.State.ball.held==a.id,"rabbit retains ball");}
            {var s=Setup(AnimalKind.Penguin);s.State.players[1].y=650;s.Action(0,"skill");Step(s,60);Check(s.State.ice.Count>=8,"slide ice trail");Step(s,200);Check(s.State.ice.Count>0,"extended ice life");Step(s,220);Check(s.State.ice.Count==0,"ice expiration");}
            {var s=Setup(AnimalKind.Rabbit);var a=s.State.players[0];s.State.players[1].y=650;Check(!s.Action(0,"skill"),"rabbit passive skill");for(int i=0;i<3;i++){Check(s.Action(0,"dash"),"rabbit dash stock");Step(s,13);}Check(!s.Action(0,"dash")&&a.cd.skill>8,"rabbit recharge gate");Step(s,450);Check(a.charges==3&&s.Action(0,"dash"),"rabbit refill");}
            {float[] travel=new float[3];for(int i=0;i<3;i++){var s=Setup(AnimalKind.Penguin);var a=s.State.players[0];s.State.players[1].y=650;a.input=new V2(1,0);if(i>0)s.State.ice.Add(new IceState{x=a.x,y=a.y,r=1000,owner=i==1?a.id:"enemy"});float x=a.x;Step(s,20);travel[i]=a.x-x;}Check(Mathf.Abs(travel[1]/travel[0]-1.35f)<.001f&&travel[2]<travel[0],"own ice speed and foreign slow");}
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);var arena=UnityEngine.Object.FindFirstObjectByType<ArenaController>();arena.ui.Bind(arena);arena.selectedAnimal=AnimalKind.Rabbit;arena.StartMatch(ArenaMode.Practice);var f=arena.GetComponent<ArenaFrontEnd>();f.opening.SetActive(false);f.account.SetActive(false);f.home.SetActive(false);arena.ui.UpdateHud(arena.Match,arena.scenePlayers);Check(arena.ui.skill.displayOnly&&arena.ui.dash.status.text=="3/3","rabbit UI");ArenaValidation.CaptureRuntime(arena,"Rabbit-Three-Dash-Mobile",844,390);
            Debug.Log("SKILL_REWORK_PASS: normal tumbles, horizontal carry both directions, four ultimate immunities, slide ice expiration, rabbit stocks and UI");EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
        }
    }
}
