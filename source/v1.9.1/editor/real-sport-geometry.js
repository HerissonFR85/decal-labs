/* Independent scale-accurate sports linework for Décal Labs.
 * Sources: IFAB Laws 2026/27 Law 1 https://theifab.com/laws/latest/the-field-of-play/
 * FIBA Official Basketball Rules 2024 v1.0a, Art 2, diagrams 1/3 pp6-10:
 * https://assets.fiba.basketball/image/upload/documents-corporate-fiba-official-rules-2024-v10a.pdf
 * NFL 2026 rulebook Rule 1 sections 1/2 and field diagrams:
 * https://operations.nfl.com/rules-officiating/2026-nfl-rulebook
 * World Rugby Law 1 https://passport.world.rugby/laws-of-the-game/laws-by-number/1-the-ground
 * World Rugby pitch marking https://www.world.rugby/the-game/facilities-equipment/planning/pitch-design
 * NBA Rule 1 https://official.nba.com/rule-no-1-court-dimensions-equipment/
 * MLB field + 2023 bases https://www.mlb.com/glossary/rules/field-dimensions
 * https://www.mlb.com/glossary/rules/base-sizes
 * https://www.mlb.com/news/basepath-measurements-with-new-bigger-bases
 * Baseball fence/soil geometry is a representative preset, not unique MLB geometry.
 * Transparent decal, not a certified construction drawing. FIBA court dimensions
 * exclude 5 cm boundary lines; the painted decal extent is 28.10 x 15.10 m,
 * with the lines entirely outside the 28 x 15 m interior datum. External
 * centre-line extensions and other exterior court marks are omitted.
 * FIBA drawing shows only the outer free-throw semicircle, no dashed inner arc.
 * NBA diagram (Official 2025-26 Rules, p.8) gives 94 x 50 ft inside dimensions;
 * the 2-inch exterior boundary yields painted extent 28.7528 x 15.3416 m.
 * https://cdn.nba.com/manage/2026/01/Official-2025-26-NBA-Playing-Rules.pdf
 * NFL exterior six-foot white border, bench marks, pylons and equipment omitted.
 */
function realSportSVG(key,color) {
  if(typeof color!=="string"||!/^#[0-9a-f]{6}$/i.test(color))throw new TypeError("Expected #RRGGBB line colour");
  const aliases={soccer:"soccer",football:"soccer",ifab:"soccer",basket:"basket",basketball:"basket",fiba:"basket",nfl:"nfl",americanFootball:"nfl","american-football":"nfl",rugby:"rugby",nba:"nba",baseball:"baseball",mlb:"baseball"};
  const kind=Object.prototype.hasOwnProperty.call(aliases,key)?aliases[key]:null;
  if(!kind)throw new RangeError("Unknown sports field");
  const meta={soccer:[105,68,4096,2652],basket:[28,15,4096,2200],nfl:[109.728,48.768,4032,1792],rugby:[120,70,4096,2388],nba:[28.6512,15.24,4096,2184],baseball:[144,144,4096,4096]}[kind], [W,H,PW,PH]=meta;
  const f=n=>String(Number(n.toFixed(7))), p=(...v)=>v.map(f).join(" ");
  const line=(x1,y1,x2,y2,sw)=>'<path d="M '+p(x1,y1)+' L '+p(x2,y2)+'"'+(sw?' stroke-width="'+f(sw)+'"':'')+'/>';
  const path=(d,extra="")=>'<path d="'+d+'"'+(extra?' '+extra:'')+'/>';
  const circ=(cx,cy,r,extra="")=>'<circle cx="'+f(cx)+'" cy="'+f(cy)+'" r="'+f(r)+'"'+(extra?' '+extra:'')+'/>';
  const rect=(x,y,w,h,extra="")=>'<rect x="'+f(x)+'" y="'+f(y)+'" width="'+f(w)+'" height="'+f(h)+'"'+(extra?' '+extra:'')+'/>';
  const group=(transform,s)=>'<g transform="'+transform+'">'+s+'</g>';
  const fill='fill="'+color+'" stroke="none"';
  let body="", sw;
  if(kind==="soccer"){
    sw=.12;const q=sw/2, mid=H/2,r=9.15-q;
    const area=(depth,side)=>path('M '+p(q,mid-side+q)+' H '+f(depth-q)+' V '+f(mid+side-q)+' H '+f(q));
    const dx=16.5-q-11,dy=Math.sqrt(r*r-dx*dx);
    const corner=path('M '+p(0,1-q)+' A '+p(1-q,1-q)+' 0 0 0 '+p(1-q,0));
    const half=area(5.5,3.66+5.5)+area(16.5,3.66+16.5)+
       circ(11,mid,.11,fill)+
       path('M '+p(16.5-q,mid-dy)+' A '+p(r,r)+' 0 0 1 '+p(16.5-q,mid+dy))+
       corner+group('translate(0 '+H+') scale(1 -1)',corner);
    body=rect(q,q,W-sw,H-sw)+line(W/2,q,W/2,H-q)+circ(W/2,mid,r)+circ(W/2,mid,.11,fill)+half+group('translate('+W+' 0) scale(-1 1)',half);
  } else if(kind==="basket"){
    sw=.05;const q=sw/2,mid=H/2,ft=5.8-q,low=mid-2.45+q,high=mid+2.45-q,basketX=1.575, r=6.75-q,top=.9+q, dy=mid-top,
      join=basketX+Math.sqrt(r*r-dy*dy), noChargeRadius=1.3-q,fr=1.8-q;
    let half=path('M '+p(0,low)+' H '+f(ft)+' V '+f(high)+' H 0')+
      path('M '+p(ft,mid-fr)+' A '+p(fr,fr)+' 0 0 1 '+p(ft,mid+fr))+
      path('M '+p(0,top)+' H '+f(join)+' A '+p(r,r)+' 0 0 1 '+p(join,H-top)+' H 0')+
      path('M '+p(1.2,mid-noChargeRadius)+' H '+f(basketX)+' A '+p(noChargeRadius,noChargeRadius)+' 0 0 1 '+p(basketX,mid+noChargeRadius)+' H 1.2');
    // Free-throw lane rebound marks. Diagram 3: 0.1 m projections, starts at
    // 1.75 m, 0.85 m space, 0.40 m neutral band, 0.85 m + 0.85 m.
    for(const x of [1.75,3.0,3.85,4.7]){
      // x=3.0 is the high edge of the neutral zone; band itself replaces its mark.
      if(x===3.0)continue;
      half+=line(x,low-q-.1,x,low-q)+line(x,high+q,x,high+q+.1);
    }
    half+=rect(2.6,low-q-.1,.4,.1,fill)+rect(2.6,high+q,.4,.1,fill);
    body=rect(-q,-q,W+sw,H+sw)+line(W/2,0,W/2,H)+circ(W/2,mid,fr)+half+group('translate('+W+' 0) scale(-1 1)',half);
  } else if(kind==="rugby"){
    // 100 x 70 m playing field plus two 10 m in-goals; no run-off.
    // 10 cm selected uniform paint width (World Rugby recommends <= 12 cm).
    sw=.10;const q=sw/2, mid=H/2;
    body=rect(q,q,W-sw,H-sw);
    // Try lines and 22 m reference lines, and halfway.
    for(const x of [10,32,60,88,110])body+=line(x,q,x,H-q);
    // 5 m longitudinal dashes along touch offsets 5 m and 15 m.
    // Centres at the principle transverse reference marks in the diagram.
    for(const y of [5,15,H-15,H-5])
      for(const x of [15,32,50,60,70,88,105])body+=line(x-2.5,y,x+2.5,y);
    // 10 m lines: seven discrete five-metre dashes per transverse row.
    for(const x of [50,70])
      for(const y of [5,15,25,35,45,55,65])body+=line(x,y-2.5,x,y+2.5);
    // 5 m from the try line: six five-metre dashes, two central ones
    // aligned in front of the goalposts (5.6 m between posts).
    for(const x of [15,105])
      for(const y of [5,15,mid-2.8,mid+2.8,H-15,H-5])body+=line(x,y-2.5,x,y+2.5);
    body+=line(60-.25,mid,60+.25,mid);
  } else if(kind==="nba"){
    // NBA court, dimensions in exact metric conversions from feet/inches.
    const ft=.3048,inch=.0254;sw=2*inch;
    const q=sw/2,mid=H/2,ftX=19*ft,backboard=4*ft,basketX=5.25*ft,
       low=mid-8*ft,high=mid+8*ft,fr=6*ft, arc=23.75*ft,
       top=3*ft,dy=mid-top,join=basketX+Math.sqrt(arc*arc-dy*dy),restricted=4*ft;
    let half=path('M '+p(0,low)+' H '+f(ftX)+' V '+f(high)+' H 0')+
       path('M '+p(ftX,mid-fr)+' A '+p(fr,fr)+' 0 0 1 '+p(ftX,mid+fr))+
       path('M '+p(ftX,mid+fr)+' A '+p(fr,fr)+' 0 0 1 '+p(ftX,mid-fr),'stroke-dasharray="'+p(0.35,0.22)+'"')+
       path('M '+p(0,top)+' H '+f(join)+' A '+p(arc,arc)+' 0 0 1 '+p(join,H-top)+' H 0')+
       path('M '+p(backboard,mid-restricted)+' H '+f(basketX)+' A '+p(restricted,restricted)+' 0 0 1 '+p(basketX,mid+restricted)+' H '+f(backboard));
    // Free throw lane space marks: 2 by 6 inches; spacing follows the
    // standard NBA diagram, first space from 7 ft with 1 ft neutral zone.
    for(const x of [7,11,14,17].map(n=>n*ft)){
      half+=rect(x-sw/2,low-q-6*inch,sw,6*inch,fill)+rect(x-sw/2,high+q,sw,6*inch,fill);
    }
    half+=rect(10*ft,low-q-6*inch,ft,6*inch,fill)+rect(10*ft,high+q,ft,6*inch,fill);
    // Rule 1 sideline 28 ft marks (3 ft inwards); baseline 3 ft from
    // free throw lane; 13 ft lane-side marks 3 ft away (6 inches long).
    for(const y of [0,H]){
      const inward=y===0?1:-1;half+=line(28*ft,y,28*ft,y+inward*3*ft);
    }
    for(const y of [low-3*ft,high+3*ft]){
      half+=line(0,y,6*inch,y)+line(13*ft,y-3*inch,13*ft,y+3*inch);
    }
    // Substitution-box marks, scorer table on lower sideline; within the
    // finite decal these are shown on its inside edge, as no external floor.
    body=rect(-q,-q,W+sw,H+sw)+line(W/2,0,W/2,H)+circ(W/2,mid,6*ft)+circ(W/2,mid,2*ft)+
      line(W/2-4*ft,H,W/2-4*ft,H-6*inch)+line(W/2+4*ft,H,W/2+4*ft,H-6*inch)+
      half+group('translate('+W+' 0) scale(-1 1)',half);
  } else if(kind==="baseball"){
    // MLB infield geometry; a square 144 m decal includes a representative
    // 325/400/325 foot outfield fence and the nominal 60 ft backstop distance.
    // The outfield shape, soil outline and foul-territory boundary are illustrative.
    const ft=.3048,inch=.0254, homeX=72,homeY=124,
      L=90*ft,base=18*inch,a=Math.SQRT1_2,corner=325*ft*a,cf=400*ft,
      lx=homeX-corner,rx=homeX+corner,fy=homeY-corner,cy=homeY-cf;
    sw=0.1016;
    // 325 ft foul lines to the fence. Backstop/outer fence is represented
    // by curves, not a standardized MLB stadium boundary.
    body=line(homeX,homeY,lx,fy)+line(homeX,homeY,rx,fy)+
      path('M '+p(lx,fy)+' C '+p(17,26,44,cy,homeX,cy)+' C '+p(100,cy,127,26,rx,fy),"stroke-width=\""+f(.18)+"\"");
    // All four base anchors form the exact 90 ft square. Chalk is not
    // drawn between first/second/third (this is not a painted line on MLB fields).
    const matrix='matrix('+p(a,-a,-a,-a,homeX,homeY)+')';
    let bags=rect(L-base,0,base,base,fill)+rect(0,L-base,base,base,fill)+
      rect(L-base/2,L-base/2,base,base,fill);
    body+=group(matrix,bags);
    // 17-inch home plate: tip behind, 17-inch front edge facing pitcher,
    // two 8.5-inch sides, two approximate diagonal 12-inch sides.
    const hp=17*inch;
    body+=path('M '+p(homeX,homeY)+' L '+p(homeX-hp/2,homeY-hp/2)+' V '+f(homeY-hp)+' H '+f(homeX+hp/2)+' V '+f(homeY-hp/2)+' Z',fill);
    // Rubber front edge at 60 ft 6 in from home plate rear tip, rubber
    // 24 x 6 inches. Mound outline diameter 18 ft centred at 59 ft.
    const rubberY=homeY-(60*ft+6*inch);
    body+=circ(homeX,homeY-59*ft,9*ft,"stroke-width=\""+f(.10)+"\"")+
       rect(homeX-12*inch,rubberY-6*inch,24*inch,6*inch,fill);
    // Batter boxes (4 x 6 ft) with a 6-inch gap to the plate edge.
    const bcx=hp/2+6*inch,by=homeY-hp/2-3*ft;
    body+=rect(homeX-bcx-4*ft,by,4*ft,6*ft)+rect(homeX+bcx,by,4*ft,6*ft);
    // 3-foot running lane, starting halfway to first, on foul side.
    body+=group(matrix,line(45*ft,-3*ft,90*ft,-3*ft)+line(45*ft,-3*ft,45*ft,0));
    // Thin representative dirt/grass edge between first and third beyond
    // bases (not chalk): characteristic geometry without a filled colour.
    body+=path('M '+p(homeX+L*a,homeY-L*a)+' Q '+p(homeX+L*a,homeY-2*L*a-8,homeX,homeY-2*L*a-8)+' Q '+p(homeX-L*a,homeY-2*L*a-8,homeX-L*a,homeY-L*a),"stroke-width=\""+f(.13)+"\"");
    // Nominal 60 ft backstop reference; not exact fence layout.
    body+=path('M '+p(homeX-18,homeY+6)+' Q '+p(homeX,homeY+2*60*ft-6,homeX+18,homeY+6),"stroke-width=\""+f(.18)+"\"");
  } else {
    sw=.1016;const yard=.9144,ft=.3048,inch=.0254,
      goal=10*yard, inset=8*inch, hashLen=2*ft, hashIn=70*ft+9*inch, numW=4*ft,numH=2*yard,
      gap=1*ft,mid=H/2, low=H-12*yard-numH;
    // 4-inch thin inside outline is a visual boundary for the finite decal.
    // The full six-foot NFL boundary lane is outside this texture.
    body=rect(sw/2,sw/2,W-sw,H-sw);
    // Goalward edge is exactly 10 yards from inside end line; goal mark lies
    // inside its end zone (Rule 1 §2 art.3).
    body+=line(goal-.1016,0,goal-.1016,H,.2032)+line(W-goal+.1016,0,W-goal+.1016,H,.2032);
    for(let i=1;i<100;i++){
      const x=goal+i*yard;
      if(i%5===0)body+=line(x,inset,x,H-inset);
      else {
        body+=line(x,inset,x,inset+hashLen)+line(x,H-inset-hashLen,x,H-inset);
        body+=line(x,hashIn-hashLen,x,hashIn)+line(x,H-hashIn,x,H-hashIn+hashLen);
      }
    }
    // Try marks: 1 yard long, centred 2 yards from each goal line.
    body+=line(goal+2*yard,mid-yard/2,goal+2*yard,mid+yard/2)+line(W-goal-2*yard,mid-yard/2,W-goal-2*yard,mid+yard/2);
    // Original geometrical block numerals; no fonts or external artwork.
    // Each digit occupies 4 ft x 6 ft; 1 ft between each digit and yard line.
    // Numeral morphology follows typical field stencil geometry; exact
    // NFL mandated height/12 yd baseline, no claim of proprietary font match.
    const digits={
      "0":"M .18 0 H .82 L 1 .12 V .88 L .82 1 H .18 L 0 .88 V .12 Z M .27 .2 V .8 H .73 V .2 Z",
      "1":"M .32 0 H .7 V .8 H .94 V 1 H .06 V .8 H .34 V .23 L .06 .39 V .14 Z",
      "2":"M .17 0 H .83 L 1 .12 V .43 L .84 .54 L .27 .79 V .8 H 1 V 1 H 0 V .69 L .73 .35 V .2 H .27 V .32 H 0 V .12 Z",
      "3":"M .17 0 H .83 L 1 .12 V .4 L .84 .5 L 1 .6 V .88 L .83 1 H .17 L 0 .88 V .7 H .27 V .8 H .73 V .6 H .36 V .4 H .73 V .2 H .27 V .31 H 0 V .12 Z",
      "4":"M .56 0 H .83 V .62 H 1 V .82 H .83 V 1 H .56 V .82 H 0 V .61 Z M .29 .62 H .56 V .3 Z",
      "5":"M 0 0 H 1 V .2 H .27 V .4 H .83 L 1 .52 V .88 L .83 1 H .17 L 0 .88 V .7 H .27 V .8 H .73 V .6 H 0 Z"
    };
    const number=(x,n)=>{
      const first=String(n)[0], second="0", left=x-gap-numW,right=x+gap;
      const one=(d,xx)=>group('translate('+p(xx,low)+') scale('+p(numW,numH)+')',path(digits[d],fill+' fill-rule="evenodd"'));
      let result=one(first,left)+one(second,right);
      if(n!==50){
        const toward=x<W/2?-1:1,base=toward<0?left-6*inch:right+numW+6*inch,
          y0=low+15*inch, y1=y0+18*inch, tip=base+toward*Math.sqrt((36*inch)**2-(9*inch)**2);
        result+=path('M '+p(base,y0)+' L '+p(tip,(y0+y1)/2)+' L '+p(base,y1)+' Z',fill);
      }
      return result;
    };
    let near="";
    for(let i=10;i<100;i+=10)near+=number(goal+i*yard,Math.min(i,100-i));
    body+=near+group('translate('+p(W,H)+') rotate(180)',near);
  }
  const viewBox=kind==="basket"?p(-.05,-.05,W+.10,H+.10):kind==="nba"?p(-.0508,-.0508,W+.1016,H+.1016):p(0,0,W,H);
  return '<svg xmlns="http://www.w3.org/2000/svg" width="'+PW+'" height="'+PH+'" viewBox="'+viewBox+'" preserveAspectRatio="xMidYMid meet"><g fill="none" stroke="'+color+'" stroke-width="'+f(sw)+'" stroke-linecap="butt" stroke-linejoin="miter">'+body+'</g></svg>';
}
if(typeof module!=="undefined"&&module.exports)module.exports={realSportSVG};
