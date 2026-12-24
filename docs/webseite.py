"""Erzeugt die Webseite (docs/index.html und docs/<sprache>/index.html) aus den Texten unten.
Aufruf: python docs/webseite.py   Neue Texte in allen sechs Sprachen ergänzen."""
import os
R = "https://github.com/itmkoeln/GirAncora-Releases/releases/latest"; S = "https://github.com/itmkoeln/GirAncora"
LANG = [("de", "Deutsch"), ("en", "English"), ("it", "Italiano"), ("es", "Español"), ("pt", "Português"), ("tr", "Türkçe")]
DESIGNS = ["Windows11", "Liquid", "Aero", "Glow", "Aqua", "Flat", "Standard"]
T = {
"de": dict(title="GirAncora: dein Schnellzugriff für Windows", desc="Kreisförmiger Programmstarter für Windows 10, 11 und Server. Kostenlos, quelloffen, ohne Werbung.",
 h="Schnellzugriff statt überladenem Startmenü", p="Deine wichtigsten Programme, Ordner und Links liegen in einem Kreis. Strg+Alt+Leertaste, klicken, fertig.",
 dl="Kostenlos herunterladen", req="Windows 10 und 11, Windows Server 2016 bis 2025", src="Quellcode auf GitHub", pick="Design ausprobieren",
 names=["Windows 11 Glas", "Wie macOS Golden Gate", "Windows 7 Aero", "Leuchtrand", "Wie Mac OS X", "Schlicht", "Standard"],
 f=[("Tippen und starten", "Die ersten Buchstaben genügen. Die Suche kennt alle installierten Apps, nicht nur die im Dock."),
    ("Mehrere Docks", "Eins für die Arbeit, eins für zu Hause. Sie wechseln per Mausrad, per Taste oder von selbst: nach Uhrzeit, Programm, Netzwerk oder Monitor."),
    ("Ein Klick, ganzer Arbeitstag", "Ein Ablauf öffnet Mail, Browser und Projektordner der Reihe nach, mit Pausen. Was schon läuft, bleibt in Ruhe."),
    ("Zum Fenster statt noch eins", "Läuft ein Programm schon, führt der Klick zu seinem Fenster. Sind mehrere offen, zeigt das Dock sie als Ring.")],
 sysh="Sperren, Lautstärke, Bildschirmfoto", sysp="Zwölf Aktionen von Windows lassen sich dazuholen, im Stil von Windows 7, 8, 10 oder 11. Vor dem Herunterfahren wird immer gefragt.",
 priv="Was GirAncora nicht tut", pl=["Keine Werbung, keine Vorschläge, kein Konto.", "Keine Nutzungsdaten. Ins Internet geht es nur, wenn du der Suche nach neuen Versionen zustimmst.", "Keine Installation von selbst. Du entscheidest, wann du eine neue Version holst."],
 sig="Die Dateien sind nicht signiert, deshalb kann Windows beim ersten Start warnen. Prüfsummen liegen jedem Release bei.",
 get="Holen", inst="Installer", instp="Mit Startmenü-Eintrag und sauberer Deinstallation.", port="Ohne Installation", portp="Eine EXE, läuft auch vom USB-Stick.", lic="MIT-Lizenz", alt="GirAncora mit dem Design {0} auf einem Windows-Desktop", sysalt="Dock mit Systemaktionen"),
"en": dict(title="GirAncora: quick access for Windows", desc="Circular app launcher for Windows 10, 11 and Server. Free, open source, no ads.",
 h="Quick access instead of a cluttered Start menu", p="Your most important programs, folders and links sit in a circle. Ctrl+Alt+Space, click, done.",
 dl="Download for free", req="Windows 10 and 11, Windows Server 2016 to 2025", src="Source code on GitHub", pick="Try a design",
 names=["Windows 11 glass", "Like macOS Golden Gate", "Windows 7 Aero", "Glowing edge", "Like Mac OS X", "Plain", "Default"],
 f=[("Type and start", "The first few letters are enough. Search knows every installed app, not just those in the dock."),
    ("Several docks", "One for work, one for home. Switch with the mouse wheel, a shortcut, or automatically: by time, program, network or monitor."),
    ("One click, whole workday", "A sequence opens mail, browser and project folder in order, with pauses. Whatever is already running is left alone."),
    ("To the window, not another one", "If a program is already running, a click takes you to its window. If several are open, the dock shows them as a ring.")],
 sysh="Lock, volume, screenshot", sysp="Twelve Windows actions can be added, in the style of Windows 7, 8, 10 or 11. You are always asked before shutting down.",
 priv="What GirAncora does not do", pl=["No ads, no suggestions, no account.", "No usage data. It only goes online if you agree to checks for new versions.", "No installing by itself. You decide when to get a new version."],
 sig="The files are not signed, so Windows may show a warning on first start. Checksums are included with every release.",
 get="Get it", inst="Installer", instp="With Start menu entry and clean uninstall.", port="Portable", portp="A single EXE that also runs from a USB stick.", lic="MIT license", alt="GirAncora with the design {0} on a Windows desktop", sysalt="Dock with system actions"),
"it": dict(title="GirAncora: accesso rapido per Windows", desc="Avvio rapido circolare per Windows 10, 11 e Server. Gratuito, open source, senza pubblicità.",
 h="Accesso rapido invece di un menu Start sovraccarico", p="I programmi, le cartelle e i link più importanti stanno in un cerchio. Ctrl+Alt+Spazio, clic, fatto.",
 dl="Scarica gratis", req="Windows 10 e 11, Windows Server dal 2016 al 2025", src="Codice sorgente su GitHub", pick="Prova un design",
 names=["Vetro Windows 11", "Come macOS Golden Gate", "Windows 7 Aero", "Bordo luminoso", "Come Mac OS X", "Semplice", "Predefinito"],
 f=[("Digita e avvia", "Bastano le prime lettere. La ricerca conosce tutte le app installate, non solo quelle nel dock."),
    ("Più dock", "Uno per il lavoro, uno per casa. Si cambia con la rotellina, con un tasto o da soli: per orario, programma, rete o monitor."),
    ("Un clic, tutta la giornata", "Una sequenza apre posta, browser e cartella del progetto in ordine, con pause. Ciò che è già aperto resta com'è."),
    ("Alla finestra, non un'altra", "Se un programma è già aperto, il clic porta alla sua finestra. Se sono più di una, il dock le mostra ad anello.")],
 sysh="Blocco, volume, schermata", sysp="Puoi aggiungere dodici azioni di Windows, nello stile di Windows 7, 8, 10 o 11. Prima di arrestare viene sempre chiesta conferma.",
 priv="Cosa GirAncora non fa", pl=["Niente pubblicità, niente suggerimenti, nessun account.", "Nessun dato di utilizzo. Va online solo se accetti la ricerca di nuove versioni.", "Nessuna installazione automatica. Decidi tu quando aggiornare."],
 sig="I file non sono firmati, quindi Windows può mostrare un avviso al primo avvio. Ogni release include le somme di controllo.",
 get="Scaricalo", inst="Programma di installazione", instp="Con voce nel menu Start e disinstallazione pulita.", port="Portatile", portp="Un solo EXE, funziona anche da chiavetta USB.", lic="Licenza MIT", alt="GirAncora con il design {0} su un desktop Windows", sysalt="Dock con azioni di sistema"),
"es": dict(title="GirAncora: acceso rápido para Windows", desc="Lanzador circular para Windows 10, 11 y Server. Gratis, de código abierto, sin anuncios.",
 h="Acceso rápido en lugar de un menú Inicio sobrecargado", p="Tus programas, carpetas y enlaces más importantes están en un círculo. Ctrl+Alt+Espacio, clic y listo.",
 dl="Descargar gratis", req="Windows 10 y 11, Windows Server 2016 a 2025", src="Código fuente en GitHub", pick="Prueba un diseño",
 names=["Cristal Windows 11", "Como macOS Golden Gate", "Windows 7 Aero", "Borde luminoso", "Como Mac OS X", "Sencillo", "Predeterminado"],
 f=[("Escribe e inicia", "Bastan las primeras letras. La búsqueda conoce todas las aplicaciones instaladas, no solo las del dock."),
    ("Varios docks", "Uno para el trabajo, otro para casa. Cambian con la rueda, con una tecla o solos: por hora, programa, red o monitor."),
    ("Un clic, toda la jornada", "Una secuencia abre correo, navegador y carpeta del proyecto en orden, con pausas. Lo que ya está abierto no se toca."),
    ("A la ventana, no a otra más", "Si un programa ya está abierto, el clic lleva a su ventana. Si hay varias, el dock las muestra en anillo.")],
 sysh="Bloquear, volumen, captura", sysp="Puedes añadir doce acciones de Windows, con el estilo de Windows 7, 8, 10 u 11. Antes de apagar siempre se pregunta.",
 priv="Lo que GirAncora no hace", pl=["Sin anuncios, sin sugerencias, sin cuenta.", "Sin datos de uso. Solo se conecta si aceptas la búsqueda de versiones nuevas.", "No instala nada por su cuenta. Tú decides cuándo actualizar."],
 sig="Los archivos no están firmados, por lo que Windows puede mostrar un aviso la primera vez. Cada versión incluye sumas de comprobación.",
 get="Consíguelo", inst="Instalador", instp="Con entrada en el menú Inicio y desinstalación limpia.", port="Portátil", portp="Un solo EXE, también desde una memoria USB.", lic="Licencia MIT", alt="GirAncora con el diseño {0} en un escritorio de Windows", sysalt="Dock con acciones del sistema"),
"pt": dict(title="GirAncora: acesso rápido para o Windows", desc="Lançador circular para Windows 10, 11 e Server. Gratuito, de código aberto, sem publicidade.",
 h="Acesso rápido em vez de um menu Iniciar sobrecarregado", p="Os seus programas, pastas e ligações mais importantes estão num círculo. Ctrl+Alt+Espaço, clique e pronto.",
 dl="Transferir grátis", req="Windows 10 e 11, Windows Server 2016 a 2025", src="Código-fonte no GitHub", pick="Experimente um design",
 names=["Vidro Windows 11", "Como o macOS Golden Gate", "Windows 7 Aero", "Contorno luminoso", "Como o Mac OS X", "Simples", "Predefinido"],
 f=[("Escreva e inicie", "Bastam as primeiras letras. A procura conhece todas as aplicações instaladas, não só as do dock."),
    ("Vários docks", "Um para o trabalho, outro para casa. Mudam com a roda do rato, com uma tecla ou sozinhos: por hora, programa, rede ou monitor."),
    ("Um clique, o dia inteiro", "Uma sequência abre o correio, o navegador e a pasta do projeto por ordem, com pausas. O que já está aberto fica como está."),
    ("Para a janela, não mais uma", "Se um programa já está aberto, o clique leva à sua janela. Se houver várias, o dock mostra-as em anel.")],
 sysh="Bloquear, volume, captura", sysp="Pode adicionar doze ações do Windows, no estilo do Windows 7, 8, 10 ou 11. Antes de encerrar é sempre pedida confirmação.",
 priv="O que o GirAncora não faz", pl=["Sem publicidade, sem sugestões, sem conta.", "Sem dados de utilização. Só acede à internet se aceitar a procura de novas versões.", "Não instala nada sozinho. Decide quando atualizar."],
 sig="Os ficheiros não estão assinados, por isso o Windows pode mostrar um aviso no primeiro arranque. Cada versão inclui somas de verificação.",
 get="Obter", inst="Instalador", instp="Com entrada no menu Iniciar e desinstalação limpa.", port="Portátil", portp="Um único EXE, também a partir de uma pen USB.", lic="Licença MIT", alt="GirAncora com o design {0} num ambiente de trabalho Windows", sysalt="Dock com ações do sistema"),
"tr": dict(title="GirAncora: Windows için hızlı erişim", desc="Windows 10, 11 ve Server için dairesel program başlatıcı. Ücretsiz, açık kaynak, reklamsız.",
 h="Kalabalık Başlat menüsü yerine hızlı erişim", p="En önemli programlarınız, klasörleriniz ve bağlantılarınız bir dairede. Ctrl+Alt+Boşluk, tıklayın, tamam.",
 dl="Ücretsiz indir", req="Windows 10 ve 11, Windows Server 2016–2025", src="GitHub'da kaynak kod", pick="Bir tasarım deneyin",
 names=["Windows 11 cam", "macOS Golden Gate gibi", "Windows 7 Aero", "Parlak kenar", "Mac OS X gibi", "Sade", "Varsayılan"],
 f=[("Yazın ve başlatın", "İlk harfler yeter. Arama yalnızca dock'takileri değil, yüklü tüm uygulamaları bilir."),
    ("Birden çok dock", "Biri iş, biri ev için. Fare tekerleğiyle, tuşla veya kendiliğinden değişir: saate, programa, ağa ya da monitöre göre."),
    ("Tek tık, bütün iş günü", "Bir dizi; postayı, tarayıcıyı ve proje klasörünü sırayla, aralarda bekleyerek açar. Zaten açık olana dokunmaz."),
    ("Yeni pencere değil, açık olan", "Program zaten çalışıyorsa tıklama onun penceresine götürür. Birden çoksa dock onları halka olarak gösterir.")],
 sysh="Kilit, ses, ekran görüntüsü", sysp="Windows'un on iki işlemi Windows 7, 8, 10 veya 11 stilinde eklenebilir. Kapatmadan önce her zaman sorulur.",
 priv="GirAncora'nın yapmadıkları", pl=["Reklam yok, öneri yok, hesap yok.", "Kullanım verisi yok. Yalnızca yeni sürüm denetimine izin verirseniz internete bağlanır.", "Kendiliğinden kurulum yok. Ne zaman güncelleyeceğinize siz karar verirsiniz."],
 sig="Dosyalar imzalı değildir, bu yüzden Windows ilk başlatmada uyarı gösterebilir. Her sürümle birlikte sağlama toplamları verilir.",
 get="Edinin", inst="Kurulum programı", instp="Başlat menüsü girişi ve temiz kaldırma ile.", port="Taşınabilir", portp="Tek bir EXE, USB bellekten de çalışır.", lic="MIT lisansı", alt="Windows masaüstünde {0} tasarımıyla GirAncora", sysalt="Sistem işlemleri içeren dock"),
}
CSS = """
:root{--nacht:#141d3f;--tief:#0e1430;--koralle:#f08a5c;--papier:#f6f3ee;--text:#1c2140;--leise:#5a607c;--linie:#ddd6ca}
*{box-sizing:border-box}html{scroll-behavior:smooth}
body{margin:0;font:17px/1.6 "Segoe UI Variable Text","Segoe UI",system-ui,sans-serif;color:var(--text);background:var(--papier)}
a{color:inherit}a:focus-visible,button:focus-visible{outline:3px solid var(--koralle);outline-offset:3px;border-radius:6px}
.w{max-width:1080px;margin:0 auto;padding:0 24px}
.kopf{color:#fff;background:radial-gradient(60% 70% at 78% 40%,#5a4a86 0,transparent 70%),linear-gradient(135deg,var(--tief),var(--nacht) 45%,#6b3f5f 80%,#c9694f)}
nav{display:flex;flex-wrap:wrap;gap:8px 18px;align-items:center;padding:18px 0;font-size:15px}
nav b{font-size:19px;margin-right:auto;display:flex;gap:10px;align-items:center}nav img{width:30px;height:30px}
nav a{text-decoration:none;opacity:.78;padding:4px 0}nav a:hover,nav a[aria-current]{opacity:1;text-decoration:underline;text-underline-offset:5px}
.held{display:grid;grid-template-columns:1.05fr 1fr;gap:48px;align-items:center;padding:36px 0 64px}
h1{font:700 clamp(34px,5vw,54px)/1.08 "Segoe UI Variable Display","Segoe UI",system-ui,sans-serif;margin:0 0 18px;letter-spacing:-.02em;text-wrap:balance}
.held p{font-size:20px;margin:0 0 28px;max-width:32em;color:#e6e4f2}
.knopf{display:inline-block;background:var(--koralle);color:#1a1230;font-weight:650;text-decoration:none;padding:14px 26px;border-radius:999px}
.knopf:hover{background:#ffa277}.held small{display:block;margin-top:14px;color:#cfcbe3;font-size:15px}
.dock{position:relative;width:min(100%,430px);aspect-ratio:1;margin:0 auto}
.dock img{position:absolute;inset:0;width:100%;height:100%;border-radius:50%;opacity:0;transform:rotate(-14deg) scale(.94);transition:opacity .35s,transform .5s cubic-bezier(.2,.9,.3,1.1)}
.dock img.an{opacity:1;transform:none}
.wahl{display:flex;flex-wrap:wrap;gap:8px;justify-content:center;margin-top:24px}
.wahl button{font:inherit;font-size:14px;color:#fff;background:#ffffff1c;border:1px solid #ffffff3a;border-radius:999px;padding:7px 14px;cursor:pointer;min-height:36px}
.wahl button:hover{background:#ffffff30}.wahl button[aria-pressed=true]{background:#fff;color:var(--nacht);border-color:#fff}
section{padding:72px 0}h2{font:700 32px/1.2 "Segoe UI Variable Display","Segoe UI",system-ui,sans-serif;margin:0 0 12px;letter-spacing:-.01em;text-wrap:balance}
.vier{display:grid;grid-template-columns:1fr 1fr;gap:44px 64px}.vier h2{font-size:25px}.vier p,.zwei p{margin:0;color:var(--leise);max-width:34em}
.zwei{display:grid;grid-template-columns:1fr 1.2fr;gap:56px;align-items:center}.zwei img{width:min(100%,380px);border-radius:50%;display:block;margin:0 auto}
.hell{background:#fff;border-block:1px solid var(--linie)}
ul{list-style:none;margin:20px 0 0;padding:0}li{padding:16px 0;border-top:1px solid var(--linie);font-size:19px;max-width:44em}
.holen{background:var(--nacht);color:#fff}.holen .vier p{color:#c9cbe4}.holen h3{margin:0 0 4px;font-size:20px}.holen .hin{color:#c9cbe4;font-size:15px;max-width:46em;margin:28px 0 0}
.holen .knopf{margin-top:32px}footer{background:var(--tief);color:#c3c6df;font-size:15px;padding:26px 0}footer .w{display:flex;flex-wrap:wrap;gap:8px 24px}
@media(max-width:820px){.held,.zwei,.vier{grid-template-columns:1fr;gap:36px}.held{padding-top:12px}section{padding:52px 0}nav b{width:100%}}
@media(prefers-reduced-motion:reduce){*{transition:none!important;scroll-behavior:auto!important}}
"""
here = os.path.dirname(os.path.abspath(__file__))
for code, _ in LANG:
    t = T[code]; up = "" if code == "de" else "../"
    links = "".join('<a href="%s" lang="%s"%s>%s</a>' % ((up + ("" if c == "de" else c + "/")) or "./", c, ' aria-current="page"' if c == code else "", n) for c, n in LANG)
    alt = "".join('<link rel="alternate" hreflang="%s" href="https://itmkoeln.github.io/GirAncora/%s">' % (c, "" if c == "de" else c + "/") for c, _ in LANG)
    imgs = "".join('<img src="%sbilder/%s.jpg" width="430" height="430" alt="%s"%s>' % (up, d, t["alt"].format(n), ' class="an"' if i == 0 else ' loading="lazy" aria-hidden="true"') for i, (d, n) in enumerate(zip(DESIGNS, t["names"])))
    btn = "".join('<button type="button" aria-pressed="%s">%s</button>' % ("true" if i == 0 else "false", n) for i, n in enumerate(t["names"]))
    html = f"""<!DOCTYPE html>
<html lang="{code}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>{t['title']}</title><meta name="description" content="{t['desc']}"><link rel="icon" href="{up}bilder/icon.png">{alt}
<meta property="og:title" content="{t['title']}"><meta property="og:description" content="{t['desc']}"><meta property="og:image" content="https://itmkoeln.github.io/GirAncora/bilder/Windows11.jpg">
<style>{CSS}</style></head><body>
<header class="kopf"><div class="w"><nav><b><img src="{up}bilder/icon.png" alt="">GirAncora</b>{links}</nav>
<div class="held"><div><h1>{t['h']}</h1><p>{t['p']}</p><a class="knopf" href="{R}">{t['dl']}</a><small>{t['req']}</small></div>
<div><div class="dock">{imgs}</div><div class="wahl" role="group" aria-label="{t['pick']}">{btn}</div></div></div></div></header>
<main><section class="w vier">{"".join(f"<div><h2>{a}</h2><p>{b}</p></div>" for a, b in t['f'])}</section>
<section class="hell"><div class="w zwei"><img src="{up}bilder/System.jpg" width="380" height="380" loading="lazy" alt="{t['sysalt']}"><div><h2>{t['sysh']}</h2><p>{t['sysp']}</p></div></div></section>
<section class="w"><h2>{t['priv']}</h2><ul>{"".join(f"<li>{x}</li>" for x in t['pl'])}</ul></section>
<section class="holen"><div class="w"><h2>{t['get']}</h2><div class="vier"><div><h3>{t['inst']}</h3><p>{t['instp']}</p></div><div><h3>{t['port']}</h3><p>{t['portp']}</p></div></div>
<a class="knopf" href="{R}">{t['dl']}</a><p class="hin">{t['sig']}</p></div></section></main>
<footer><div class="w"><span>© 2026 Thomas Müller (itm)</span><span>{t['lic']}</span><a href="{S}">{t['src']}</a></div></footer>
<script>const b=[...document.querySelectorAll('.wahl button')],i=[...document.querySelectorAll('.dock img')];b.forEach((x,n)=>x.onclick=()=>{{b.forEach((y,m)=>y.setAttribute('aria-pressed',m===n));i.forEach((y,m)=>{{y.classList.toggle('an',m===n);m===n?y.removeAttribute('aria-hidden'):y.setAttribute('aria-hidden','true')}})}});</script>
</body></html>
"""
    folder = here if code == "de" else os.path.join(here, code)
    os.makedirs(folder, exist_ok=True)
    open(os.path.join(folder, "index.html"), "w", encoding="utf-8", newline="\n").write(html)
