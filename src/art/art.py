import cairosvg,random
random.seed(7)
def land(id,x,y,w,h,kind):
    # little landscape "wallpaper" clipped to a screen
    if kind=='day':
        sky=('#ff9a6b','#ffd29a','#7a5cff'); sun='#fff1c9'; hills=('#8a4fd3','#5b34a8','#34206f')
    else:
        sky=('#0d2a55','#1f7f9e','#081833'); sun='#eafcff'; hills=('#17637f','#0f4560','#0a2a42')
    s=f'<clipPath id="c{id}"><rect x="{x}" y="{y}" width="{w}" height="{h}" rx="3"/></clipPath><linearGradient id="s{id}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{sky[2]}"/><stop offset=".55" stop-color="{sky[0]}"/><stop offset="1" stop-color="{sky[1]}"/></linearGradient><g clip-path="url(#c{id})"><rect x="{x}" y="{y}" width="{w}" height="{h}" fill="url(#s{id})"/>'
    if kind=='night':
        for _ in range(38):
            s+=f'<circle cx="{x+random.random()*w:.1f}" cy="{y+random.random()*h*.5:.1f}" r="{random.choice([.35,.5,.8])}" fill="#fff" opacity="{random.uniform(.4,1):.2f}"/>'
        s+=f'<path d="M{x} {y+h*.34} C{x+w*.3} {y+h*.05},{x+w*.5} {y+h*.55},{x+w} {y+h*.18} L{x+w} {y+h*.36} C{x+w*.55} {y+h*.7},{x+w*.3} {y+h*.22},{x} {y+h*.5}Z" fill="#4df0b8" opacity=".28"/>'
    s+=f'<circle cx="{x+w*.68}" cy="{y+h*.42}" r="{h*.13}" fill="{sun}" opacity=".95"/><circle cx="{x+w*.68}" cy="{y+h*.42}" r="{h*.21}" fill="{sun}" opacity=".18"/>'
    s+=f'<path d="M{x} {y+h*.66} L{x+w*.18} {y+h*.42} L{x+w*.33} {y+h*.62} L{x+w*.5} {y+h*.46} L{x+w*.72} {y+h*.68} L{x+w*.88} {y+h*.52} L{x+w} {y+h*.64} V{y+h} H{x}Z" fill="{hills[0]}"/>'
    s+=f'<path d="M{x} {y+h*.78} C{x+w*.2} {y+h*.62},{x+w*.4} {y+h*.84},{x+w*.6} {y+h*.74} S{x+w*.9} {y+h*.66},{x+w} {y+h*.76} V{y+h} H{x}Z" fill="{hills[1]}"/><path d="M{x} {y+h*.9} C{x+w*.3} {y+h*.78},{x+w*.6} {y+h*.98},{x+w} {y+h*.86} V{y+h} H{x}Z" fill="{hills[2]}"/>'
    return s+'</g>'
def desktop(id,x,y,w,h):
    s=land(id,x,y,w,h,'day')
    X,Y,W,H=x+w*.1,y+h*.16,w*.46,h*.5
    s+=f'<rect x="{X}" y="{Y}" width="{W}" height="{H}" rx="2" fill="#f6f8ff" opacity=".96"/><rect x="{X}" y="{Y}" width="{W}" height="{H*.18}" rx="2" fill="#3b82f6"/>'
    for i,l in enumerate((.8,.62,.72,.4)): s+=f'<rect x="{X+W*.08}" y="{Y+H*(.3+.16*i)}" width="{W*l}" height="{H*.07}" rx="1" fill="#b9c4dc"/>'
    s+=f'<rect x="{x}" y="{y+h-h*.08}" width="{w}" height="{h*.08}" fill="#10162a" opacity=".85"/>'
    for i in range(5): s+=f'<rect x="{x+w*(.4+.04*i)}" y="{y+h*.94}" width="{w*.024}" height="{h*.04}" rx=".6" fill="{["#60a5fa","#f59e0b","#34d399","#f472b6","#c4b5fd"][i]}"/>'
    return s
def laptop(tv,lit):
    s='<ellipse cx="430" cy="106" rx="175" ry="112" fill="url(#gt)"/>'
    X,Y,W,H=345,55,170,106
    s+=f'<rect x="{X-5}" y="{Y-5}" width="{W+10}" height="{H+11}" rx="8" fill="#c9cfdf"/><rect x="{X-3.6}" y="{Y-3.6}" width="{W+7.2}" height="{H+8.4}" rx="6.8" fill="#07080e"/>'
    if tv=='off': s+=f'<rect x="{X}" y="{Y}" width="{W}" height="{H}" rx="3" fill="#0c0f1d"/>'
    elif tv=='extend':
        s+=land('t',X,Y,W,H,'night')
        x,y,w,h=X+W*.12,Y+H*.17,W*.5,H*.52
        s+=f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="3" fill="#f6f8ff" opacity=".95"/>'+''.join(f'<circle cx="{x+5+i*5}" cy="{y+5}" r="1.5" fill="{c}"/>' for i,c in enumerate(("#2dd4bf","#60a5fa","#a78bfa")))
        s+=''.join(f'<rect x="{x+7+i*11}" y="{y+h-6-b}" width="7" height="{b}" rx="1.2" fill="{c}"/>' for i,(b,c) in enumerate(((14,"#93c5fd"),(24,"#60a5fa"),(18,"#2dd4bf"),(32,"#3b82f6"),(27,"#a78bfa"))))
    else: s+=desktop('t',X,Y,W,H)
    s+=f'<rect x="{X}" y="{Y}" width="{W}" height="{H}" rx="3" fill="url(#gloss)"/><circle cx="{X+W/2}" cy="{Y-1.8}" r="1" fill="#39405c"/>'
    s+='<path d="M322 163 H538 L534 169.5 Q533 171 530 171 H330 Q327 171 326 169.5Z" fill="#aab2c8"/><rect x="322" y="161.5" width="216" height="4" rx="2" fill="#dfe4f1"/><path d="M412 161.5 h36 q-1 3 -4 3 h-28 q-3 0 -4 -3Z" fill="#9aa3bb"/>'
    s+='<rect x="300" y="171" width="256" height="7" rx="2" fill="url(#wood)"/><rect x="314" y="178" width="6" height="24" fill="#3a2826"/><rect x="536" y="178" width="6" height="24" fill="#3a2826"/>'
    return s
def desk():
    s=''
    s+='<ellipse cx="118" cy="118" rx="130" ry="88" fill="url(#gp)"/>'
    s+='<rect x="54" y="72" width="136" height="82" rx="4.5" fill="#07080f"/><rect x="54.5" y="72.5" width="135" height="81" rx="4.5" fill="none" stroke="#454c74"/>'+desktop('p',58,76,128,73)
    s+='<rect x="58" y="76" width="128" height="73" rx="3" fill="url(#gloss)"/><path d="M115 154 h14 l3 13 h-20Z" fill="#171a2c"/><rect x="101" y="165.6" width="42" height="3" rx="1.5" fill="#232842"/>'
    s+='<rect x="18" y="168.5" width="214" height="7" rx="2" fill="url(#wood)"/><rect x="30" y="175" width="6" height="26" fill="#3a2826"/><rect x="214" y="175" width="6" height="26" fill="#3a2826"/>'
    s+='<rect x="196" y="163.8" width="13" height="4.8" rx="2.3" fill="#d6dcf2"/>'
    # plant
    s+='<g transform="translate(33 168)"><path d="M0 -12 C-13 -18,-14 -32,-8 -38 C-2 -30,0 -22,0 -12Z" fill="#2f9e78"/><path d="M1 -12 C0 -28,6 -40,13 -44 C15 -32,10 -20,1 -12Z" fill="#46c08f"/><path d="M0 -12 C6 -20,15 -22,20 -20 C16 -12,8 -10,0 -12Z" fill="#268564"/><path d="M-8 -13 H9 L7 0 H-6Z" fill="#e07a5f"/><rect x="-9" y="-15" width="19" height="3.6" rx="1" fill="#f0937a"/></g>'
    return s
def scene(tv,lap=False):
    lit=tv!='off'; col={'off':'#3b82f6','extend':'#2dd4bf','copy':'#fb923c'}[tv]
    s=f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 560 210"><defs>
<linearGradient id="wall" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#1b2147"/><stop offset=".55" stop-color="#1a1c38"/><stop offset="1" stop-color="#12142a"/></linearGradient>
<linearGradient id="floor" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1a1a30"/><stop offset="1" stop-color="#12141a"/></linearGradient>
<radialGradient id="gt"><stop offset="0" stop-color="{col}" stop-opacity="{.5 if lit else .12}"/><stop offset="1" stop-color="{col}" stop-opacity="0"/></radialGradient>
<radialGradient id="gp"><stop offset="0" stop-color="#f0885a" stop-opacity=".34"/><stop offset="1" stop-color="#f0885a" stop-opacity="0"/></radialGradient>
<radialGradient id="gl"><stop offset="0" stop-color="#ffd58a" stop-opacity=".5"/><stop offset="1" stop-color="#ffd58a" stop-opacity="0"/></radialGradient>
<linearGradient id="wood" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#6a4a3c"/><stop offset="1" stop-color="#3f2b28"/></linearGradient>
<linearGradient id="gloss" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#fff" stop-opacity=".14"/><stop offset=".45" stop-color="#fff" stop-opacity="0"/></linearGradient></defs>
<rect width="560" height="210" fill="url(#wall)"/><rect y="176" width="560" height="34" fill="url(#floor)"/><rect y="175.4" width="560" height="1" fill="#2f3563"/>'''
    # hanging lamp
    s+='<ellipse cx="262" cy="62" rx="85" ry="75" fill="url(#gl)"/><path d="M262 0 V30" stroke="#0b0d18" stroke-width="1.6"/><path d="M246 46 C246 34,254 29,262 29 S278 34,278 46Z" fill="#e8a94d"/><ellipse cx="262" cy="46" rx="16" ry="3" fill="#fff0c4"/>'
    if lap: return s+laptop(tv,lit)+desk()+'</svg>'
    # tv
    s+='<ellipse cx="430" cy="96" rx="185" ry="125" fill="url(#gt)"/>'
    s+='<rect x="318" y="34" width="222" height="126" rx="5" fill="#05060b"/><rect x="318.5" y="34.5" width="221" height="125" rx="5" fill="none" stroke="#454c74" stroke-width="1"/>'
    X,Y,W,H=322,38,214,118
    if tv=='off': s+=f'<rect x="{X}" y="{Y}" width="{W}" height="{H}" rx="3" fill="#0c0f1d"/>'
    elif tv=='extend':
        s+=land('t',X,Y,W,H,'night')
        s+=f'<rect x="{X+14}" y="{Y+H-13}" width="{W-28}" height="2.6" rx="1.3" fill="#fff" opacity=".35"/><rect x="{X+14}" y="{Y+H-13}" width="{(W-28)*.42}" height="2.6" rx="1.3" fill="#fff"/><circle cx="{X+14+(W-28)*.42}" cy="{Y+H-11.7}" r="3" fill="#fff"/>'
    else: s+=desktop('t',X,Y,W,H)
    s+=f'<rect x="{X}" y="{Y}" width="{W}" height="{H}" rx="3" fill="url(#gloss)"/>'
    s+='<path d="M372 160 L366 169 M486 160 L492 169" stroke="#0a0c15" stroke-width="3" stroke-linecap="round"/>'
    # console, box, remote
    s+='<rect x="304" y="168" width="250" height="22" rx="3" fill="url(#wood)"/><path d="M387 170 V188 M470 170 V188" stroke="#2c1d1c" stroke-width="1"/><circle cx="381" cy="179" r="1.4" fill="#d9b98f"/><circle cx="394" cy="179" r="1.4" fill="#d9b98f"/><rect x="316" y="190" width="5" height="9" fill="#2c1d1c"/><rect x="537" y="190" width="5" height="9" fill="#2c1d1c"/>'
    s+=f'<rect x="412" y="160" width="32" height="8.4" rx="2.6" fill="#0a0c14" stroke="#5a628c" stroke-width=".7"/><circle cx="439" cy="164.3" r="1.1" fill="{"#fff" if lit else "#7f88ad"}"/>'
    return s+desk()+'</svg>'
for lap in (False,True):
    for t in ('off','extend','copy'): cairosvg.svg2png(bytestring=scene(t,lap).encode(),write_to=f'hero_{"mac_" if lap else ""}{t}.png',output_width=1680,output_height=630)
