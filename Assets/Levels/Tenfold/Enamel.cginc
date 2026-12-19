// Finish numbers correspond to Enamel() in Editor/Inlay.cs, matched to Haru level roads.
float _LetterTime;
float lineInk(float x,float thickness) {return 1.-smoothstep(thickness,thickness+.044,abs(x));}
float2 spin45(float2 p) {return float2(p.x+p.y,p.y-p.x)*.707107;}
float clockDial(float2 q,float radius) {
 float d=length(q)/radius;
 float angle=atan2(q.y,q.x+.0001);
 float tick=abs(frac(12*angle/6.2831853+.5)-.5);
 float inset=lineInk(d-.89,.016)+lineInk(d-.46,.005);
 inset+=step(.57,d)*step(d,.81)*lineInk(tick,.032);
 return saturate(inset);
}
float3 riverLamp(float2 xz,float seconds) {
 // Each individual floating river lantern sits on the 3m festival grid (or (870,858) centerpiece)
 float2 q=xz-float2(870.,858.);
 bool centerpiece=length(q)<1.35;
 float2 cell=centerpiece?q*.68:(xz-round(xz/3.)*3.);
 float d=length(cell);
 float angle=atan2(cell.x,cell.y+.0001);
 float flower=.46+.16*cos(8.*angle);
 float petal=smoothstep(.01,.10,flower-d)*smoothstep(.16,.28,d);
 float ring=lineInk(d-.58,.024)+lineInk(d-.24,.020);
 float pulse=.5+.5*cos(9.2*(_LetterTime-.35*seconds));
 // Replicate Haru LevelSpringFestival hedeng -> hedeng_liang step-on illumination
 float lit=1.-smoothstep(-.06,.48,seconds-_LetterTime);
 float3 unlitCol=float3(.95,.45,.16);
 float3 litCol=float3(1.42,1.14,.52);
 float3 tint=lerp(unlitCol,litCol,.22+.68*lit+.10*pulse);
 tint=lerp(tint,float3(.88,.18,.08),.72*petal);
 tint=lerp(tint,float3(1.22,.94,.36),saturate(ring*.85));
 tint+=float3(.38,.32,.14)*lit*(1.-smoothstep(.02,.32,d));
 return tint;
}
float3 inkSurface(float3 body,int kind,float2 p) {
 float time=_LetterTime;
 float seconds=(p.x+p.y)/9.6;
 if (kind==1) {
  // Level0b crisp snow-white path with subtle powder-blue drift & frost sparkle
  float2 q=spin45(p);
  float drift=smoothstep(.45,.98,cos(q.y*.82+sin(q.x*.38)));
  body=lerp(body,float3(.84,.93,.99),.14*(1.-drift));
  body+=float3(.04,.05,.06)*drift;
 } else if (kind==2) {
  // LevelAutumnB golden-ochre park path with warm stone joints
  float2 path=spin45(p)/float2(2.6,1.65);
  path.x+=.5*floor(path.y);
  float2 seam=abs(frac(path)-.5);
  float dapple=.5+.5*sin(p.x*.9+cos(p.y*.8));
  body=lerp(body,float3(1.,.78,.28),.18*dapple);
  body*=1.-.14*smoothstep(.455,.497,max(seam.x,seam.y));
 } else if (kind==3) {
  // LevelStorm wet slate cliff road with raindrop rings & lightning reflection
  float2 q=p*float2(.55,.42);
  float stone=abs(frac(q.x+.2*floor(q.y))-.5)+abs(frac(q.y)-.5);
  float lightning=1.-smoothstep(.0,.69,min(abs(time-21.875),abs(time-24.375)));
  float2 cell=frac(p*.72)-.5;
  float drop=lineInk(length(cell)-frac(time*1.9+dot(floor(p*.72),float2(.37,.61)))*.42,.018);
  body*=.92+.08*sin(q.x+q.y+time*3.4);
  body+=float3(.24,.38,.48)*(.32+1.15*lightning)*lineInk(stone-.58,.004);
  body+=float3(.35,.55,.68)*drop*(.35+.65*lightning);
 } else if (kind==4) {
  // LevelChinaB cubedPath carved pale jade-stone courtyard slabs
  float2 t=abs(frac(p/2.25+.5)-.5);
  float border=max(t.x,t.y);
  body=lerp(body,float3(.66,.61,.52),smoothstep(.465,.50,border));
  body*=1.-.10*lineInk(t.x+t.y-.80,.005);
 } else if (kind==5) {
  // LevelHeaven warm ivory-gold temple bridge marble
  float2 q=spin45(p);
  float lines=abs(frac(q.x/3.6+.5)-.5);
  float cross=abs(frac(q.y/4.5)-.5);
  body=lerp(body,float3(.95,.76,.36),.45*lineInk(lines-.42,.012)+.18*smoothstep(.47,.50,cross));
 } else if (kind==7) {
  // LevelFaded8bit: golden wire.mat traces on obsidian PCB (60-63.5s) -> cyber rooftop CarpetLine neon (64-70s)
  bool copper=seconds<63.5;
  float2 a=p-float2(300,294),b=p-float2(324,318),c=p-float2(336,328.5);
  float2 q=copper?a:(dot(b,b)<dot(c,c)?b:c);
  float d=max(abs(q.x),abs(q.y));
  float current=pow(saturate(cos((seconds*.55-time)*10.0531)),7.);
  if (copper) {
   float2 tr=abs(frac(p/.75)-.5);
   float wireLine=smoothstep(.39,.47,min(tr.x,tr.y));
   float3 goldWire=float3(1.38,1.22,.18)*(.78+.58*current);
   body=lerp(body,goldWire,.58*wireLine+.22*current);
  } else {
   float2 grid=abs(frac(p/1.5+.5)-.5);
   float neon=smoothstep(.44,.495,max(grid.x,grid.y));
   float3 cyanLine=float3(.36,1.34,1.42)*(.75+.58*current);
   body=lerp(body,cyanLine,.64*neon+.18*current);
  }
  if (d<1.68) {
   float chip=lineInk(d-1.44,.074)+lineInk(d-1.06,.024);
   float core=1.-smoothstep(.81,.9,d);
   float3 spec=copper?float3(1.,.93,.22):float3(.42,.98,1.);
   body=lerp(float3(.02,.03,.06),spec,saturate(chip+core*.85));
   body+=spec*current*.35;
  }
 } else if (kind==8) {
  // LevelTheEnd industrial plank-and-steel truss deck with clockwork dials
  float dial=max(clockDial(p-float2(344.8,336),2.25),clockDial(p-float2(352.5,342),2.31));
  dial=max(dial,clockDial(p-float2(360,348.3),1.86));
  dial=max(dial,max(clockDial(p-float2(363,359),1.36),clockDial(p-float2(372,369),1.33)));
  float2 plank=spin45(p)/float2(.85,3.2);
  float2 seam=abs(frac(plank)-.5);
  body*=1.-.18*smoothstep(.44,.495,max(seam.x,seam.y));
  body=lerp(body,float3(.28,.16,.09),.58*dial);
  body+=.09*float3(1.,.68,.28)*sin(4.*seconds+floor(min(78.,time)*1.6));
 } else if (kind==9 || kind==10) {
  // LevelBeginning crystal time-road (9) & LevelTheJournay glacier floor (10)
  float2 q=spin45(p)*float2(.58,.46);
  float crack=abs(sin(q.y+q.x*.73+.22*sin(q.y*3))+sin(q.x)*.78);
  float edge=1.-smoothstep(.006,.068,crack);
  if(kind==9) {
   float ring=abs(frac(length(p-float2(432,429))/3.2)-.5);
   body*=.86+.14*smoothstep(.2,.5,ring);
   body+=float3(.24,.46,.58)*(edge+.42*lineInk(ring-.42,.008));
  } else {
   body=lerp(body,float3(.32,.74,.92),.34*edge+.24*smoothstep(.3,.85,sin(q.y+sin(q.x))));
   body+=float3(.06,.08,.10)*sin(time*1.3+q.x);
  }
 } else if (kind==11) {
  // LevelTheJournay weathered wooden pier planks
  float2 board=p/float2(.86,5.2);
  board.y+=.37*floor(board.x);
  body*=.88+.12*frac(floor(board.x)*.27+floor(board.y)*.91);
  body*=.68+.32*smoothstep(.0,.038,min(frac(board.x),frac(board.y)*6));
 } else if (kind==12) {
  // LevelTheJournay shamo_LU wind-rippled desert sandstone blocks
  float ripple=.53*p.y+1.15*p.x+.91*sin(p.y*.7)+.42*sin(p.x*1.07);
  float2 block=abs(frac(spin45(p)/2.4)-.5);
  body*=.93+.055*sin(ripple)+.038*sin(3*ripple);
  body*=1.-.10*smoothstep(.465,.498,max(block.x,block.y));
 } else if (kind==13) {
  // LevelTheJournay shiqiao dark basalt viaduct with glowing magma veins
  float2 q=spin45(p)*float2(.37,.25);
  q.x+=.16*abs(frac(q.y)-.5);
  q.y+=.48*floor(q.x);
  float2 edge=abs(frac(q)-.5);
  float split=smoothstep(.455,.50,max(edge.x,edge.y));
  float pulse=saturate(.72*cos(p.x*.64+time*2.6)+.62*sin(.85*p.y));
  body*=.86+.18*frac(dot(floor(q),float2(.271,.463)));
  body=lerp(body,lerp(float3(.22,.08,.14),float3(1.,.38,.05),pulse),split);
 } else if (kind==14) {
  // LevelTheJournay daqiao crisp white monumental viaduct masonry
  float2 masonry=spin45(p)/float2(1.8,2.8);
  masonry.x+=.5*floor(masonry.y);
  float2 jt=abs(frac(masonry)-.5);
  body=lerp(body,float3(.76,.84,.93),.28*smoothstep(.46,.498,max(jt.x,jt.y)));
 } else if (kind==15) {
  // LevelAlley Path_pave sunlit village cobblestones
  float2 brick=p/float2(1.36,.88);
  brick.x+=.5*fmod(floor(brick.y),2.);
  float2 edge=abs(frac(brick)-.5);
  float light=frac(dot(floor(brick),float2(.431,.713)));
  float mortar=smoothstep(.40,.5,max(max(edge.x,edge.y),(edge.x+edge.y)*.58));
  body=lerp(lerp(body,float3(1.,.92,.68),.48*light),float3(.58,.52,.42),mortar*.72);
 } else if (kind==16) {
  // The Loong (跳舞的线《龙》): monochrome Shuimohua ink-wash brushstroke & dry-brush feibai scroll road
  float2 q=spin45(p);
  float bristle=.5+.5*sin(q.x*6.8+sin(q.y*.42)*1.6);
  float dryBrush=smoothstep(.58,.95,cos(q.x*14.5+sin(q.y*.85)*2.1));
  float wash=.5+.5*sin(q.y*.26+cos(q.x*.35)*1.4);
  float2 stone=q/float2(1.65,2.4);
  stone.x+=.5*fmod(floor(stone.y),2.);
  float2 jt=abs(frac(stone)-.5);
  float seam=smoothstep(.455,.498,max(jt.x,jt.y));
  // Xuan rice-paper base diffused with wet sumi-ink wash & concentrated ink brush edges
  float3 xuan=float3(.95,.94,.90);
  float3 midInk=float3(.48,.51,.55);
  float3 darkInk=float3(.20,.22,.26);
  float edgeInk=smoothstep(.55,1.38,abs(frac(q.x/3.+.5)-.5)*3.);
  body=lerp(xuan,midInk,saturate(.28*wash+.24*(1.-bristle)+.26*seam));
  body=lerp(body,darkInk,saturate(.46*edgeInk*(.65+.35*bristle)+.18*seam));
  body=lerp(body,xuan,.34*dryBrush*(1.-.5*edgeInk));
 } else if (kind==17) {
  // LevelSamurai hinoki timber & vermilion lacquer bridge planks
  float2 q=spin45(p);
  float plank=abs(frac(q.y/.78)-.5);
  float rail=abs(frac(q.x/3.6+.5)-.5);
  float lanternGlow=.5+.5*sin(1.4*q.x-3.4*time);
  body*=1.-.15*smoothstep(.44,.496,plank);
  body=lerp(body,float3(.78,.20,.16),.42*lineInk(rail-.44,.012));
  body+=float3(.16,.09,.03)*lanternGlow;
 } else if (kind==18) {
  // LevelAlley (青石巷 80%): authentic Path_MAT blue-slate Qingshi flagstones with sunlit step glow!
  float2 slab=spin45(p)/float2(1.42,.92);
  slab.x+=.5*fmod(floor(slab.y),2.);
  float2 edge=abs(frac(slab)-.5);
  float tone=frac(dot(floor(slab),float2(.373,.619)));
  float mortar=smoothstep(.42,.498,max(max(edge.x,edge.y),(edge.x+edge.y)*.58));
  float glow=1.-smoothstep(-.05,1.2,seconds-time);
  float3 stone=lerp(body,float3(.48,.62,.86),.36*tone);
  stone=lerp(stone,float3(.95,.92,.88),.24*glow);
  body=lerp(stone,float3(.34,.42,.38),mortar*.62);
 }
 else if (kind==19) {
  // Shuimohua (水墨飞白与浓淡墨韵) brushwork texture for the Chinese Loong
  float2 q=spin45(p);
  float hair=sin(q.x*18.+sin(q.y*2.4)*2.2);
  float feibai=smoothstep(.62,.96,hair)*smoothstep(.35,.78,body.r);
  float blot=.5+.5*sin(p.x*1.7+cos(p.y*1.9)*1.8);
  body*=lerp(.84,1.12,blot);
  body=lerp(body,float3(.95,.94,.90),.42*feibai);
 }
 return body;
}
