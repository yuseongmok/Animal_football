using UnityEngine;
namespace AnimalFootball {
 public sealed class UnicornView:MonoBehaviour {
  public Sprite[] poses;public SpriteRenderer body;ArenaController arena;PlayerState player;MatchState match;Transform fxRoot;Sprite star;Texture2D starTexture;
  readonly LineRenderer[,] swirls=new LineRenderer[2,3];readonly SpriteRenderer[,] stars=new SpriteRenderer[2,10];readonly SpriteRenderer[] buffs=new SpriteRenderer[4];
  readonly SpriteRenderer[] meteorStars=new SpriteRenderer[8],meteorTrails=new SpriteRenderer[8],meteorTargets=new SpriteRenderer[8];
  readonly SpriteRenderer[,,] clouds=new SpriteRenderer[2,2,18];
  readonly LineRenderer[,] roadStripes=new LineRenderer[2,7];
  int eventId;float lastClock=-1;string previous;TurtleImpactFX impacts;MeteorImpactFX meteorFX;
  void Ensure(){if(arena!=null)return;arena=FindFirstObjectByType<ArenaController>();var root=new GameObject("Unicorn pooled effects");fxRoot=root.transform;fxRoot.SetParent(arena.effectsRoot,false);
   starTexture=new Texture2D(64,64,TextureFormat.RGBA32,false);starTexture.wrapMode=TextureWrapMode.Clamp;var pixels=new Color[4096];for(int y=0;y<64;y++)for(int x=0;x<64;x++){float dx=x-31.5f,dy=y-31.5f,a=Mathf.Atan2(dy,dx)-Mathf.PI/2,sector=Mathf.Repeat(a,Mathf.PI*2/5);float radius=Mathf.Lerp(28,12,Mathf.PingPong(sector/(Mathf.PI/5),1));pixels[y*64+x]=new Color(1,1,1,Mathf.Clamp01(radius-Mathf.Sqrt(dx*dx+dy*dy)));}starTexture.SetPixels(pixels);starTexture.Apply();star=Sprite.Create(starTexture,new Rect(0,0,64,64),Vector2.one*.5f,64);
   SpriteRenderer Make(string name,Sprite sprite,int order){var go=new GameObject(name);go.transform.SetParent(fxRoot,false);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=arena.spriteMaterial;sr.sortingOrder=order;sr.enabled=false;return sr;}
   for(int i=0;i<2;i++){for(int j=0;j<3;j++){var go=new GameObject("Spiral ribbon");go.transform.SetParent(fxRoot,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=arena.spriteMaterial;l.positionCount=40;l.useWorldSpace=true;l.startWidth=l.endWidth=.11f;l.sortingOrder=780+j;l.numCapVertices=3;l.enabled=false;swirls[i,j]=l;}
    for(int j=0;j<10;j++)stars[i,j]=Make("Orbiting star",star,790+j);
    for(int j=0;j<7;j++){var go=new GameObject("Rainbow stripe");go.transform.SetParent(fxRoot,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=arena.spriteMaterial;l.positionCount=2;l.useWorldSpace=true;l.startWidth=l.endWidth=450f/7/50;l.sortingOrder=25;l.numCapVertices=0;l.enabled=false;roadStripes[i,j]=l;}
   }

   for(int i=0;i<2;i++)for(int end=0;end<2;end++)for(int j=0;j<18;j++)clouds[i,end,j]=Make("Rainbow cloud puff",arena.circleSprite,j<9?26:27);
   for(int i=0;i<4;i++)buffs[i]=Make("Rainbow buff ring",arena.ringSprite,39);
   for(int i=0;i<8;i++){meteorStars[i]=Make("Falling rainbow star",star,1100);meteorTrails[i]=Make("Meteor tail",arena.circleSprite,1090);meteorTargets[i]=Make("Meteor landing marker",arena.ringSprite,45);}
   impacts=root.AddComponent<TurtleImpactFX>();impacts.Init(arena);meteorFX=root.AddComponent<MeteorImpactFX>();meteorFX.Init(arena,star);
  }
  public void Present(PlayerState p,MatchState m){player=p;match=m;Render();}
  void LateUpdate(){if(player!=null)Render();}
  void OnDestroy(){if(fxRoot!=null)Destroy(fxRoot.gameObject);if(star!=null)Destroy(star);if(starTexture!=null)Destroy(starTexture);}
  void Render(){Ensure();var p=player;var m=match;bool active=arena.InMatch&&m.phase=="playing"&&m.goalDelay<=0;float dt=lastClock<0?0:Mathf.Clamp(m.clock-lastClock,0,.05f);if(m.clock<lastClock)eventId=0;lastClock=m.clock;
   int pose=0;float sy=.72f,sx=.72f,y=0,angle=0;
   if(p.mode=="star_cast"){float a=.36f-p.modeTime;pose=a<.18f?1:2;angle=a<.18f?5:-5;sx*=a<.18f?1.04f:1.08f;}
   else if(p.mode=="rainbow_cast"){float a=.6f-p.modeTime;pose=a<.32f?3:a<.49f?4:5;y=a<.32f?Mathf.Sin(a/.32f*Mathf.PI)*.12f:0;sy*=a>=.32f&&a<.49f?.9f:1;}
   else if(p.runSpeed>0&&p.stun<=0){y=Mathf.Abs(Mathf.Sin(m.clock*13))*.07f;angle=Mathf.Sin(m.clock*13)*2;}
   var motion=body.transform.parent;motion.localPosition=Vector3.zero;motion.localRotation=Quaternion.identity;motion.localScale=Vector3.one;body.sprite=poses[pose];body.transform.localScale=Vector3.Lerp(body.transform.localScale,new Vector3(sx,sy,1),dt>0?1-Mathf.Exp(-35*dt):1);body.transform.localPosition=new Vector3(0,y,0);body.transform.localRotation=Quaternion.Euler(0,0,angle);
   for(int i=0;i<2;i++){for(int j=0;j<3;j++)swirls[i,j].enabled=false;for(int j=0;j<10;j++)stars[i,j].enabled=false;for(int j=0;j<7;j++)roadStripes[i,j].enabled=false;}foreach(var b in buffs)b.enabled=false;foreach(var cloud in clouds)cloud.enabled=false;for(int i=0;i<8;i++)meteorStars[i].enabled=meteorTrails[i].enabled=meteorTargets[i].enabled=false;
   meteorFX.HideTrails();int slot=0;if(active)foreach(var s in m.vortices){if(s.owner!=p.id||slot>=2)continue;int i=slot++;var center=ArenaSimulation.World(s.x,s.y);float fade=Mathf.Clamp01(s.life/.15f);
    for(int j=0;j<3;j++){var l=swirls[i,j];l.enabled=true;var c=Color.HSVToRGB(.7f+j*.1f,.35f,1);c.a=.95f*fade;l.startColor=l.endColor=c;for(int k=0;k<40;k++){float t=k/39f,a=t*Mathf.PI*2.2f+m.clock*10+j*2.1f,r=(.25f+t*.95f)*1.2f;l.SetPosition(k,center+new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.6f+t*.7f,0));}}
    for(int j=0;j<10;j++){var sr=stars[i,j];sr.enabled=true;float a=m.clock*(j%2==0?8:-6)+j*2.4f,r=(.55f+(j%3)*.24f)*1.2f;sr.transform.position=center+new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.7f+.35f,0);sr.transform.localScale=Vector3.one*(.2f+(j%3)*.07f)*1.2f;sr.transform.localRotation=Quaternion.Euler(0,0,m.clock*170+j*35);sr.color=new Color(1,.94f,.55f,fade);}
   }
   slot=0;bool ownsRoad=false;if(active)foreach(var r in m.rainbows){if(r.owner!=p.id||slot>=2)continue;ownsRoad=true;int i=slot++;float reveal=Mathf.Clamp01((6-r.life)/.25f),alpha=Mathf.Min(reveal,Mathf.Clamp01(r.life/.6f))*.48f;
    Vector3 Point(float along,float side){return ArenaSimulation.World(Mathf.Clamp(r.x+r.fx*along-r.fy*side,80,1320),Mathf.Clamp(r.y+r.fy*along+r.fx*side,55,705));}
    float top=Mathf.Max(55,r.y-225),bottom=Mathf.Min(705,r.y+225);
    for(int j=0;j<7;j++){float side=(top+(j+.5f)*(bottom-top)/7-r.y)*reveal;var line=roadStripes[i,j];line.enabled=true;line.startWidth=line.endWidth=(bottom-top)/7/50*reveal;line.SetPosition(0,Point(-r.backLength*reveal,side));line.SetPosition(1,Point(r.length*reveal,side));var color=Color.HSVToRGB(j/7f,.65f,1);color.a=alpha;line.startColor=line.endColor=color;}
    for(int end=0;end<2;end++)for(int j=0;j<18;j++){int puff=j%9;bool highlight=j>=9;float t=puff/8f,cy=Mathf.Lerp(top+22,bottom-22,t),cx=(end==0?86:1314)+(end==0?1:-1)*(12+Mathf.Sin(puff*2.4f)*15);float bob=Mathf.Sin(m.clock*2+puff*.7f)*2;var c=clouds[i,end,j];c.enabled=true;c.transform.position=ArenaSimulation.World(Mathf.Lerp(r.x,cx,reveal),r.y+(cy-r.y)*reveal+bob+(highlight?-5:4));float size=(76+Mathf.Sin(puff*1.7f)*12)*reveal;c.transform.localScale=new Vector3(size*(highlight?.92f:1.08f)/50,((bottom-top)/8+34)*reveal/50,1)/arena.circleSprite.bounds.size.x;c.color=highlight?new Color(1,.99f,1,alpha/ .48f*.94f):new Color(.73f,.83f,.96f,alpha/.48f*.9f);}
   }
   slot=0;if(active)foreach(var meteor in m.starMeteors){if(meteor.owner!=p.id||slot>=8)continue;int i=slot++;float t=Mathf.Clamp01(1-meteor.life/.32f);var at=ArenaSimulation.World(meteor.x,meteor.y);var offset=new Vector3(-(1-t)*2.2f,(1-t)*4.8f,0);var sr=meteorStars[i];sr.enabled=true;sr.transform.position=at+offset;sr.transform.localScale=Vector3.one*(.8f+.25f*t);sr.transform.localRotation=Quaternion.Euler(0,0,t*65);sr.color=new Color(1,.94f,.38f);
    meteorFX.Trail(i,sr.transform.position,t);
    var marker=meteorTargets[i];marker.enabled=true;marker.transform.position=at;marker.transform.localScale=Vector3.one*2.6f/arena.ringSprite.bounds.size.x;marker.color=new Color(1,.93f,.5f,.35f+.45f*t);
   }
   if(ownsRoad)for(int i=0;i<m.players.Count&&i<4;i++){var q=m.players[i];if(!ArenaSimulation.OnRainbow(m,q))continue;var b=buffs[i];b.enabled=true;b.transform.position=ArenaSimulation.World(q.x,q.y);b.transform.localScale=new Vector3(1.35f,.55f,1)/arena.ringSprite.bounds.size.x;var c=Color.HSVToRGB(Mathf.Repeat(m.clock*.3f,1),.5f,1);c.a=.8f;b.color=c;}
   if(active)foreach(var e in m.effects)if(e.side==p.side&&e.id>eventId&&(e.type=="star_launch"||e.type=="star_catch"||e.type=="star_release"||e.type=="rainbow_open"||e.type=="star_meteor")){eventId=e.id;bool meteorHit=e.type=="star_meteor"&&e.quality=="hit";UISound.Cue(meteorHit?"star_meteor_hit":e.type);if(e.type!="star_launch")impacts.Burst(e.x,e.y,e.type=="star_release"||e.type=="star_meteor",m.clock,e.type=="star_meteor"?(meteorHit?1.8f:1.1f):.6f);if(e.type=="star_meteor"){meteorFX.Burst(e.x,e.y,m.clock,meteorHit);if(meteorHit&&p.side==arena.LocalSide)arena.GetComponent<ArenaFeel>().Impact(true,.1f,35);var local=m.players.Find(q=>q.side==arena.LocalSide);if(local!=null&&Vector2.Distance(new Vector2(local.x,local.y),new Vector2(e.x,e.y))<240)arena.GetComponent<ArenaFeel>().Impact(false,meteorHit?.1f:.035f);}if(e.type=="rainbow_open"&&p.side==arena.LocalSide)arena.GetComponent<ArenaFeel>().Impact(true,.07f,35);}
   impacts.Render(m.clock,active);meteorFX.Render(m.clock,active);previous=p.mode;
  }
 }
}
