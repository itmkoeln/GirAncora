# GirAncora

[Deutsch](README.md) · [English](README.en.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · **Türkçe** · [Français](README.fr.md)

Windows 10, 11 ve Windows Server 2016–2025 için dairesel program başlatıcı.

**Kalabalık Başlat menüsü yerine hızlı erişim:** en önemli programlarınız, klasörleriniz ve bağlantılarınız bir dairede, tek tuş uzağınızda. Reklam yok, öneri yok, hesap yok.

**[Son sürümü indir](https://github.com/itmkoeln/GirAncora-Releases/releases/latest)**

Adı İtalyanca *giro* (daire) ve *ancora* (çapa) sözcüklerinden gelir; “gira ancora” “dönmeye devam ediyor” demektir. Fikir Circle Dock'tan gelir, kod tamamen yenidir.

## Kullanım

| İşlem | Etki |
|---|---|
| Ctrl+Alt+Boşluk | Dock'u açar veya kapatır |
| Ortada fare tekerleği, Ctrl+Page Down/Up | Birden çok dock varsa değiştirir |
| Fare tekerleği, ok tuşları | Döndürür |
| Ctrl+fare tekerleği | Saydamlığı değiştirir |
| Tıklama | Öğeyi başlatır, grubu veya klasörü açar |
| Çalışan bir programa tıklama | Penceresine geçer; birden çok pencere halka olarak görünür |
| Orta tıklama | Grup: içindekilerin tümünü başlatır. Program: yeni pencere |
| Grubun ortasına tıklama, Esc | Geri döner; Esc en üst düzeyde dock'u kapatır |
| Ctrl+Shift+F veya ortaya tıklama, sonra yazma | Yüklü tüm uygulamaları arar ve başlatır; sağ ok tamamlar |
| Bir programı basılı tutma | Son dosyaları halka olarak gösterir |
| Dosyayı bir programa sürükleme | Onunla açar; klasörde dock kopyalama mı taşıma mı diye sorar |
| Ctrl+Shift+Enter | Yönetici olarak başlatır |
| Tab | Klavyeyle simge seçer |
| Dosya, klasör veya bağlantı sürükleme | Ekler |
| Simgeyi sürükleme | Sıralar, gruba bırakır, ortaya bırakma = bir üst düzey |
| Ortayı veya boş alanı sürükleme | Dock'u taşır |
| Sağ tıklama | Tüm işlevleri içeren menü |
| Ctrl+Shift+E, Ctrl+Shift+Del | Düzenler, kaldırır |

Tüm tuşlar **Ayarlar > Kullanım > Kısayollar** bölümünden değiştirilebilir. Dock Windows ile başlar, son konumunda açılır ve isteğe göre önde veya arka planda, pencerelerin arkasında ve masaüstünün önünde kalır. Sağ tıklamayla veya **Kullanım** bölümünden değiştirilir.

**Mini dock:** **Ayarlar** > **Kullanım** altında ekranın kenarında küçük bir daire açabilirsin. En çok beş simge gösterir ve hep görünür. Ortasına tıklayınca büyük dock yanında açılır. Taşımak için sürükle; başka bir kenara veya monitöre de gidebilir. Simgeleri sağ tıkla seçersin.

**Dışarı sürükleme ve kaldırma:** Bir dosyayı, klasörü veya programı dairenin dışına sürükleyip başka bir yere bırak, örneğin bir e-postaya ya da klasöre. Programlar kısayol, diğer her şey kopya olarak bırakılır; aslı yerinde kalır. Dairenin içinde sıralarsın. Sürüklerken orta kısım çöp kutusuna dönüşür: oraya bıraktığın şey bir sorudan sonra dock’tan kaldırılır.

**Yelpaze:** Ayarlarda **Bir programın üzerine gelince pencereleri, dosyaları ve görevleri göster** açıkken işaretçi bir programın üzerinde durunca yanında bir liste açılır: açık pencereler, son kullanılan dosyalar ve “Yeni gizli pencere” gibi görevler.

## Arama, hesaplama, dönüştürme

Arama, uygulamaları ve Windows Ayarları sayfalarını bulur. Hesaplar (`12*7`, `200+10%`) ve dönüştürür (`5 km in mi`, `20 usd in eur`).

**Ayarlar > Kullanım** altında daha fazlasını açabilirsin; başlangıçta kapalıdır:

- **Komutlar:** “zamanlayıcı 10 makarna”, “alarm 14:30”, “görev süt yarın”, “rahatsız etme 1h” veya “not …”. Ayar sayfaları da böyle bulunur.
- **Web araması:** “g Köln” Google’da, “d” DuckDuckGo’da, “k” OpenStreetMap haritasında arar. Kendi kısaltmalarını **Gelişmiş** altına ekle. Metin ancak açtığında tarayıcıya gider.
- **Emojiler:** “:gülmek” uygun işaretleri gösterir, bir tık kopyalar.
- **Kişiler:** bilgisayarındaki bir vCard dosyasından. Bir tık e-postayı veya telefonu açar.

**Dosyalarda arama:** Giriş `?` ile başlarsa, örneğin `?sözleşme`, uygulama ve komutların ardından bu sözcüğü içeren dosyalar da gelir. GirAncora bunun için Windows’un kendi araması için zaten tuttuğu dizine sorar; kendisi dosya okumaz ve internete bir şey göndermez. Yalnızca Windows’un dizine aldıkları bulunur.

## Dock'lar, diziler ve sistem işlemleri

Ortaya sağ tıklayın: **Dock'lar** altında örneğin iş ve ev için yenilerini oluşturun. Her birinin kendi kısayolu olabilir veya kendiliğinden görünebilir: saat ve güne, etkin programa, ağa, monitör sayısına, Uzak Masaüstü'ne, pile veya var olan bir dosyaya göre, birleştirilerek de. **Ekle** altında ayrıca **Dizi** (sırayla, bekleyerek birden çok program) ve kilitleme, ses, ekran görüntüsü gibi **Sistem işlemleri** bulunur.

Bir simgenin hep görünmesi gerekmez: **sağ tıkla > Yalnızca şu durumda göster…** onu saate, ağa, programa, monitörlere ve daha fazlasına bağlar. Gizlenenleri merkeze sağ tıklayarak bulursun. Belirli bir USB sürücüsünü taktığında bir sıra kendiliğinden başlayabilir (sürücüye sağ tıkla).

**Kaydetme:** **Ekle** > **Dizi kaydet**, hangi programları sırayla başlattığını ve pencerelerinin nerede durduğunu hatırlar. Sonunda aradaki duraklamaların diziye girip girmeyeceğine sen karar verirsin. Tuşlar, dosyalar ve web siteleri kaydedilmez.

**Koşulları birleştirme:** Dock, simge ve kurallarda “**kendin birleştir (ve/veya)**” seç ve her koşulun “ve” ile mi “veya” ile mi bağlanacağını belirle. Önce “ve” geçerlidir: Ofis ağı ve pazartesiden cumaya, veya üç monitör.

**Kurallar:** **Dock'lar** > **Kurallar** altında bir kural, geçerli olduğu sürece “Rahatsız etme”yi açar ya da bir dizi veya pencere düzeni önerir. Bildirime tıklamadan hiçbir şey başlamaz.

**Profiller:** **Dock'lar > Profilleri yönet** altında iş ve özel hayat ya da birden çok kişi için başka profiller oluşturursun. Her birinin kendi dock'ları, ayarları, takvimleri, görevleri, notları, düzenleri ve dizileri vardır. Yeni profil boş başlar veya her şeyi kopyalar. Koşullarla GirAncora kendiliğinden geçer, örneğin şirketin Wi-Fi ağında ya da iş çıkışında; bildirime tıklamak seni geri götürür. Geçişte GirAncora kısaca yeniden başlar, çalışan zamanlayıcılar birlikte taşınır.

**Parola:** Eklenen her profile parola verilebilir. Profil değiştirdiğinde, GirAncora'yı kapattığında, Windows'u kilitlediğinde veya 15 dakika işlem yapmadığında verileri şifrelenir; ardından GirAncora parolayı veya Windows Hello'yu sorar. Profil açıkken dosyaları bilgisayarda şifresiz durur. Unutulan parola sıfırlanamaz, veriler kaybolur. İlk profil parolasız kalır.

**Korunan profilin kilit süresi ve yedeği:** **Profilleri yönet** altında kaç dakika hareketsizlikten sonra profilin kilitleneceğini ayarlarsın. **Yedekle** onu şifreli olarak bir dosyaya kaydeder, **Kendiliğinden bir klasöre** bunu her kilitlenmede yapar. Başka bir bilgisayarda **Yedeği aç** ile açarsın; her zaman ek bir profil oluşur, hiçbir şeyin üzerine yazılmaz. Yedek yalnızca alındığı sırada geçerli olan parolayla açılır. Takvim ve sunucu oturumları Windows hesabına bağlıdır ve diğer bilgisayarda yeniden girilmelidir.

**Mini dock:** Dosyaları doğrudan mini dock’taki bir simgenin üzerine bırakabilirsin. Ortanın üzerinde biraz bekleyince büyük dock açılır. Okunmamış iletiler burada da simgede sayı olarak görünür.

## Birden çok monitör

**Ayarlar > Yerleşim > Monitörler** altında serbestçe taşınan tek dock, her monitörde bir dock veya yalnızca seçilen monitörlerde dock arasında seçim yaparsınız. Her monitör için dock'u seçersiniz: her yerde aynısı veya farklıları. Ortaya sağ tıklayıp **Dock'lar** altında yeni dock oluşturun.

- Bir monitörü çıkarırsanız dock'u ana monitöre geçer ve yeniden taktığınızda döner.
- **Birleşim:** soldan sağa yazın veya seçin; örneğin iki monitör için `1/2`, üç için `1/2/1`, dört için `1/2/3/4`. `0` dock yok, `a` koşullara göre otomatik demektir. Eksik dock'ları GirAncora oluşturur.
- **Profiller:** dağılım tam olarak bağlı monitörler için geçerlidir. Ofiste ve evde birer kez ayarlayın, sonra GirAncora kendiliğinden değiştirir. Aynı monitörler için birden çok profil arasında dock menüsünden geçilir.
- İsterseniz programlar dock'un monitöründe açılır ve noktalar yalnızca o monitördeki pencereleri gösterir.
- **Pencere taşıma:** simgeye sağ tıklayın veya her yerde sonraki monitör için `Ctrl+Alt+Shift+M` tuşlarına basın.

Üç mini araç birden çok monitör içindir: **Pencereleri monitörler arasında değiştir**, **Diğer monitörleri karart** (elle, tam ekranda veya Pomodoro sırasında) ve **Monitör parlaklığı**. Harici monitörlerin parlaklığı DDC/CI kullanır; bazılarında bunun önce monitör menüsünden açılması gerekir.

## Sürücüler

**Ayarlar > Sürücüler** altında ayrı ayrı açılan üç yol var; başlangıçta hiçbiri açık değildir:

- **“Sürücüler” simgesi:** tüm sürücüleri içeren bir halka açar.
- **Takılınca USB:** sürücü seçtiğiniz dock’ta kendiliğinden belirir, çıkarınca kaybolur.
- **Sabitleme:** tek bir sürücüyü sağ tıklayarak dock’ta tutun.

Simgenin çevresindeki yay dolu alanı gösterir ve az yer kalınca kırmızı olur. USB sürücülerini sağ tıklayarak güvenle çıkarırsınız; bir program bunu engellerse GirAncora, Windows’un bildirdiği ölçüde adını söyler. Bağlantısı kesilen ağ sürücülerini de oradan yeniden bağlarsınız. `\\nas\veri` gibi harfsiz paylaşımları siz girersiniz. Dahili diskler, boş kart okuyucular ve DVD sürücüleri, disketler ve bağlı olmayan ağ sürücüleri başta gizlidir; bunu her sürücü için değiştirebilirsiniz. GirAncora yalnızca bir dock sürücü gösterirken bakar.

## Kendiliğinden dolan halkalar

Bu simgeleri **Ekle > Mini araçlar** ile eklersiniz.

- **En çok kullanılanlar**, GirAncora ile en sık başlattıklarınızı gösterir. Yalnızca simge dock’tayken ve yalnızca bu bilgisayarda sayılır. Eski başlatmalar giderek daha az sayılır; sağ tıklayarak tek tek veya tümünü silersiniz.
- **Projeler**, proje klasörlerinizin alt klasörlerini gösterir, en son düzenlenen önce gelir. Bir projeyi Gezgin’de, terminalde, VS Code ve benzeri düzenleyicilerde, çözüm olarak veya deposunun sayfasında açarsınız.
- **Yer imleri**, Edge, Chrome, Vivaldi, Brave ve Firefox yer imlerini gösterir. Varsayılan tarayıcıda açılırlar. GirAncora bunları yalnızca okur; hangi tarayıcı ve profillerin görüneceğini sağ tıklayarak seçersiniz. Firefox’ta yeni oluşturulan yer imleri bazen biraz geç görünür.

**Şimdi uygun** şu an gerekeni önerir. Halka kendi başlattıklarından öğrenir: saat ve haftanın günü, önceki program, ağ ve monitörler, sıradaki randevu. Dock’undaki düzen değişmez. Yalnızca simge dock’ta olduğu sürece ve yalnızca bu bilgisayarda öğrenir; ağ, program ve randevu orada sadece sağlama toplamı olarak durur. Sağ tıklayarak hepsini silersin.

## Pencere düzenleri

Pencerelerinizi yerleştirin, sonra ortaya sağ tıklayın: **Pencere düzenleri > Şimdiki düzeni kaydet**. Bir düzeni aynı menüden, dock'ta simge olarak, kendi kısayoluyla veya aramadan açabilirsiniz. GirAncora eksik programları başlatır, diğer pencerelere dokunmaz.

**Otomatik uygula** ile düzen, tam olarak bu monitörler bağlandığında veya bir monitör profili etkinleştiğinde kullanılır; başlatmayı açmadığınız sürece yalnızca açık pencereler düzenlenir. Düzenler bu bilgisayar için geçerlidir, pencere başlıkları kaydedilmez.

**İçerik:** **Düzenleri yönet** altında her pencereye bir klasör, web sayfaları, bir dosya veya bir terminal profili verebilirsiniz. Gezgin klasörleri kaydederken kendiliğinden alınır. Önizlemede pencereleri fareyle taşırsınız. Monitörlerin yanı sıra bir dock veya zamanlama da düzeni başlatabilir.


## Sunucular ve uzaktan erişim

Merkeze sağ tıkla: **Ekle > Sunucular** altında Uzak Masaüstü bağlantılarını ve web arayüzlerini gir veya .rdp dosyalarını içe aktar; sürükleyip bırakmak da olur. Simgedeki onay işareti veya çarpı, sunucunun yanıt verip vermediğini gösterir. Bunun için GirAncora, dock görünürken ve bilgisayar kullanılırken her 30 saniyede bir bağlantı noktasına kısa bir bağlantı açar. Her öğe için sağ tıklama menüsünden kapatılabilir. Zaten açık olan oturum öne gelir. GirAncora parola kaydetmez.

**Sunucu görünümü** (merkeze sağ tıkla > Ekle > Mini araçlar) tüm sunucuları tek pencerede gösterir: yanıt süresi, son kesinti ve süresi, son 24 saatin geçmişi; konuma veya müşteriye göre sıralı ve notlu. Denetlenmeyen süreler boşluk olarak kalır; **Sürekli denetle** açıkken bilgisayar çalıştığı sürece boşluk olmaz. Bir gruba tek seferde bağlanılabilir, geçmiş CSV olarak kaydedilebilir. Notlar ayarlarda şifrelenmeden saklanır, oraya parola yazma.

## Dock paylaşma ve güncelleme

**Paylaşma:** ortaya sağ tıklayın, **Dock'lar > Bu dock'u paylaş**. `.girdock` dosyası girdileri ve simgeleri içerir; tuşları, koşulları ve girdi yollarındaki kullanıcı adlarını içermez, eklenen kısayol dosyaları değişmez. Eklemek için: **Dosyadan dock ekle** veya dosyayı dock'a sürükleyin. GirAncora önce her girdinin neyi başlattığını gösterir.

**Tek tıkla güncelleme:** yeni sürüm varsa dock menüsü en üstte gösterir. Tıkladığınızda GirAncora onu GitHub'dan indirir, SHA-256 toplamını sürümünkiyle karşılaştırır ve yeniden başlar.


## Pencere konumları

Her program sabit bir konumda açılabilir: seçtiğiniz monitörde yarı, çeyrek, üçte bir veya özel ölçüler. Öğenin özelliklerinden (sağ tıklama) ayarlayın ya da pencereyi yerleştirip **Geçerli pencere konumunu anımsa** seçeneğini kullanın. Bir **dizi** böylece tüm çalışma alanınızı tek tıklamayla geri getirir.

**Kenara koyma:** `Ctrl+Alt+Shift+B` etkin pencereyi ekrandan ve görev çubuğundan kaldırır. **Mini araçlar** altındaki **Kenara konanlar** halkasında bir tıklamayla geri getirirsin; dock’taki programa tıklamak da aynı işi görür. GirAncora’dan çıkınca tüm pencereler kendiliğinden geri gelir.

**Resim içinde resim:** `Ctrl+Alt+Shift+P` etkin pencereyi önde kalan küçük, canlı bir görüntü olarak gösterir; aynı anda birkaç tane de olur. Tıklama gerçek pencereyi getirir. Sürüklemek taşır, sağ alt köşe ya da fare tekerleği boyutu, `Ctrl` ile tekerlek opaklığı değiştirir. Sağ tıklayıp bir bölüm seçersin; orta fare düğmesi kapatır. Simge durumundaki pencere yeni görüntü vermez, ama üstü örtülü olabilir.

## Mini araçlar

**Ekle > Mini araçlar** altında zamanlayıcı ve alarm, yapışkan notlar, renk seçici (tıklama `#RRGGBB`, Shift ile `rgb()` kopyalar) ve ekran cetveli (Boşluk döndürür) bulunur. Zamanlayıcılar bu bilgisayarda kalır. Müzik veya video çalarken ortada başlık ve düğmeler görünür.

Çalışmak için ayrıca şunlar var:

- **Sistem yükü**: işlemci, bellek, ağ ve grafik dört yay olarak; tıklama en çok tüketen beş programı gösterir.
- **Pil düzeyleri**: Windows'un bildiği kadarıyla Bluetooth aygıtları, Xbox kolları ve bilgisayar.
- Gece ve gündüzü gösteren **Dünya saati**.
- **Rahatsız etme**: GirAncora bildirimleri bekler ve sonra topluca gelir; istersen zaman planına göre, randevularda veya Windows ile birlikte.
- **Pomodoro** ve mola hatırlatıcısı.

Süreleri ve kuralları **Ayarlar > Odak ve molalar** altında ayarla.

Dosyalar için **Raf** (dosya ve klasörleri üzerine sürükle, sonra başka yere sürükle; yerlerinde kalırlar), **İndirilenler** (en yeni önce) ve **Yazıcı** (yazdırmak için dosyaları üzerine sürükle) vardır. Bir sürücüye veya klasöre sağ tıkla > **Yeri ne kaplıyor?** en büyük klasör ve dosyaları gösterir, hiçbir şey silmez.

**Ses, metin ve pencereler:** **Program başına ses** her program için bir sürgü sunar ve çıkış aygıtını değiştirir. **Ekrandan metin oku** bir dikdörtgendeki yazıyı tanır ve kopyalar; bunu bilgisayarındaki Windows yapar. **Pencereleri saydamlaştır** açık her pencereyi ayarlar, çıkışta eski hâline döndürür. **Sanal masaüstleri** masaüstlerini halka olarak gösterir; **Sanal masaüstü** koşuluyla her birine ayrı dock verirsin.

**Teknik:** Normalde pencere gerektiren şeyler için halkalar. **GitHub** projelerinin derlemesini, son sürümünü ve açık kayıtlarını gösterir; özel projeler için salt okunur kendi token’ını eklersin. **Windows hizmetleri** seçtiğin hizmetleri başlatır ve durdurur. **Ağ bilgisi** adresi, yönlendiriciyi veya DNS’i tek tıkla kopyalar, **Kullanılan portlar** hangi programın beklediğini gösterir. Ayrıca **WSL**, **Docker** ve proje klasörlerinin **Git durumu** var.

**Araçlar:** **Parola oluşturucu** (kopyalar ve panoyu 30 saniye sonra temizler), bağlantılar ve misafir Wi-Fi için **QR kodu**, turlu **Kronometre**, hazır sürelerle **Çay ve mutfak**, **Süre sonunda kapat**, dock yanında **Hızlı terminal**, **Ekran büyüteci** (`+` ve `-` düzeyi değiştirir, `Esc` bitirir), kontrast ve CSS’li **Renk paleti**, birim, tarih ve alan kodları için **Dönüştürücü**, **Sözcük ve karakter say**, **Ağ hesaplayıcı** ve program başına kısayollarınla **Kopya kâğıdı**. Hepsi internetsiz çalışır.

**Gün ve günlük işler:** **Günün özeti** hava durumunu, randevuları ve görevleri gösterir, istersen ilk oturum açılışında kendiliğinden. **Gün halkası** ve **haftaya bakış** olanı ve geleni gösterir. **Alışkanlıklar** üst üste günleri sayar; **mesai bitimi** ve **su iç** hatırlatır. **Süreler ve fişler** sözleşme ve garantileri fişiyle saklar, **paketler** takip sayfasını açar. Ayrıca **bilgi kartları**, **ev bütçesi**, **çalışma süresi**, **alışveriş listesi**, **Noel takvimi** ve **pil bakımı** var. Bu bilgiler bilgisayarında kalır; yalnızca alışveriş listesi görevlerinle gezer.

**Sunum ve kullanım:** **Sunum modu** randevuları, görevleri, notları ve bildirimleri gizler. Yanında **Tuşları göster** (yalnızca bileşimler, yazılan metin asla), **Ekrana çiz**, **Spot ışığı**, **İmleci vurgula** ve **Büyük geri sayım** var. **Anahtarlar** halkası koyu modu, uyanık tutmayı ve dahasını değiştirir, **Özel karakterler** tek tıkla kopyalar, **Acil düğmesi** her şeyi kaldırıp bilgisayarı kilitler.

**Misafir modu ve kilitli gruplar:** Simgeye sağ tık, **Misafir modunda göster**; misafir modunda yalnızca bunlar görünür. **Grubu kilitle** ile işaretli grup ancak Windows Hello veya Windows parolandan sonra açılır. İkisi de meraklı tıklamaları önler ama hiçbir şeyi şifrelemez.

**Daha rahat kullanım:** **Ayarlar > Kullanım**, **Gelişmiş** altında simgeleri ortadan sağ düğmeyle sürükleyerek veya üzerinde bekleyerek başlatır, dock’u yanlışlıkla kaymaya karşı kilitlersin.

**Diğer halkalar:** **Açık programlar**, **Tarayıcılar ve profiller**, **Son kapatılanlar**, **Son Office dosyaları**, **Dosya şablonları**, **E-posta taslağı** ve **Kısayol gönder**. Hepsi yalnızca bilgisayarında okur.

**Simge başına daha fazlası:** Sağ tık, **Diğer özellikler**: Ctrl+tık ve orta tık için ikinci hedef, simgede küçük işaret, bağlantılar için tarayıcı ve profil, programlar için farklı kullanıcı, gruplar için renk. **Liste olarak aç** grupları ve klasörleri menü olarak gösterir. **Ayırıcı** dock’u bölümlere ayırır.

**Hazır dock ve biçimler:** **Ekle** altında **Şablondan yeni dock** ofis, yönetim, geliştirme, okul veya sunum için dock oluşturur. Daire ve ovalin yanında **Petek**, **Kare**, **Çeyrek daire** ve **Çubuk** var. Orta, istersen kendi resmini veya sıradaki görevi gösterir; orada tık ve tekerleğin ne yapacağını sen belirlersin.

**Diğer göstergeler:** **İnternet hızı** bağlantını ölçer, **Ekran süresi** açtıktan sonra neyle çalıştığını sayar, **Güneş ve ay** ayın evresini ve gün uzunluğunu gösterir. **Polen (Almanya)** ve **Yağmur radarı (Almanya)** Alman meteoroloji servisinden, **Döviz kurları** Avrupa Merkez Bankası’ndan, **Başka yerlerde hava** MET Norway’den gelir. Her biri yalnızca açtığında internete çıkar.

**Medya:** **Oyunlar** Steam, Epic ve GOG’dan kurulu oyunları listeler. **İnternet radyosu** adresini girdiğin istasyonları çalar, **Uyku zamanlayıcı** müziği bir süre sonra durdurur, **Sesli not** tıkla kaydeder. **OBS Studio** sahne değiştirir, kaydı ve yayını başlatır. Hareketli arka plan olarak **Müziğin ritmi** ve **Albüm kapağı** var.

**Notlarla daha fazlası:** Başlıktaki işaret notu **Kontrol listesi** yapar; kutuya tık işaretler. **⋯** menüsünde resim eklersin (`Ctrl+V` ile de) veya notu bir programa bağlarsın. Dock araması notları da bulur.

**Güvenlik ve genel bakış:** **Kamera ve mikrofon** şu anda kimin dinlediğini veya izlediğini gösterir ve mikrofonu kapatır. **Güvenlik denetimi** Windows’un virüs koruması, güvenlik duvarı, güncellemeler ve şifreleme hakkında bildirdiklerini özetler. **Kendi bağlantıları** GirAncora’nın bağlandığı her web sunucusunu listeler. **Kullanım** en sık başlatmalarını gösterir, **Dock’u resim olarak kopyala** ve **Dock’u yazdır** dock’u paylaşır.

**Kendi simgelerin ve hareket:** Sağ tık, **Simge tasarla** işaret, emoji, renk ve biçimden simge yapar. Animasyon sayfasında dock’u taşırken sallandırır veya simgeleri boştayken döndürürsün. Kendi seslerin WAV olarak bir klasöre girer. GirAncora iki kez çökerse yalnızca görünümü sıfırlamayı önerir; elle `--safe` parametresiyle olur.

**Ev, iş, yolda:** **FRITZ!Box** hattının bağlantısını, adresini ve hızını gösterir. **Yardım masası** PC künyesini kopyalar, ağ sürücülerini yeniden bağlar, ilkeleri günceller ve etki alanı parolanın ne zaman dolacağını söyler. **Duyurular** BT’nin metin dosyasını okur ve yenilikleri bildirir. **Bilinen Wi-Fi ağları** Wi-Fi değiştirir, **Trafikli yollar** yolunu trafikle açar, **Çözünürlük ve yenileme hızı** kipi değiştirir ve onaysız 15 saniyede geri döner.

**Anahtarlar** halkasında **Yolculuk modu (enerji tasarrufu)**, **Pil %20 altında tasarruf**, **Salon görünümü (büyük)** ve **Çevrimdışı bildir** var. Sunucularda sağ tıkla bakım arası verir ve **Bağlantı görünümü** seçersin.

**Bildirimler, toplantılar, pencereler:** **Bildirim geçmişi** GirAncora’nın bildirdiklerini toplar; istersen bildirimler dock tarzında çıkar. **Toplantı** sıradaki randevuyu gösterir, not oluşturur, beş dakika önce pencerelerini düzenler ve çevrimiçi toplantıda özel şeyleri gizler. **Pencereleri düzenle** pencereleri yarımlara ve üçte birlere taşır, hepsini düzenler ve önceki düzeni geri getirir.

**Dosyaları simgeye sürükle:** **Yolu kopyala**, **Sağlama toplamı** (karşılaştırmalı SHA-256), **E-postayla gönder** ve **PDF birleştir ve böl**. PDF dosyaları bilgisayarında kalır.

**Komutlar ve bağlantılar:** `GirAncora.exe --show`, `--hide`, `--timer 5 Text`, `--search Text`, `--settings`, `--open Name`, `--layout Name` çalışan dock’u yönetir. Ayarlar > Kullanım (Gelişmiş) altındaki **girancora:// bağlantılarını kabul et** ile bağlantı olarak da çalışır, örneğin `girancora://timer?minutes=5&text=Tee`, `girancora://open?name=Editor`; bir bağlantı bir şey başlatmadan önce sana sorulur.

**Görevlerin** adımları, notu ve önceliği (CalDAV ile de), listelerin rengi vardır.

**Uzantılar**: Diğer programlar veri klasöründeki `Extensions` klasörüne küçük JSON dosyaları koyar, halka bunları gösterir: `{"entries":[{"name":"Solar","value":"12,4 kWh","sign":"☀","open":"https://…"}]}`. Yabancı kod çalışmaz; programlar ve dosyalar ancak onaydan sonra açılır.

**Kendi kendine test** (Yardım) veri klasörünü, yedekleri, hedefleri ve kısayolları denetler, istersen 24 saat günlük yazar. **Programları al** (Ekle) görev çubuğundan, Başlat menüsünden, masaüstünden veya bir klasörden kısayolları kopyalar.

**Raf tüm bilgisayarlarda:** Ayarlarda **Özellikler** altında **Raf tüm bilgisayarlarda** seçeneğini açarsan rafa bırakılan dosyalar Nextcloud, OneDrive veya bir ağ sürücüsünün eşitlediği bir klasöre kopyalanır. Her bilgisayarda aynı klasörü seç; kendi veri klasörün varsa GirAncora oradaki `Ablage` alt klasörünü kullanır. Kopyalar ayarlanan gün sayısından sonra kaybolur, başlangıçta yedi. Her seferinde toplam en fazla 500 MB olabilir. Silmek tüm bilgisayarlardaki kopyayı etkiler, aslını asla.

**Ekran kaydı** (**Medya** öğesi): çizilen bir alanı, bir monitörü veya bir pencereyi video (MP4) ya da en fazla 60 saniyelik GIF olarak kaydeder. **Bilgisayarın sesini kaydet** hoparlörden çıkan sesi ekler; mikrofon asla kaydedilmez. Pencereyi taşırsan kayıt onu izler. **Bitti** düğmesine ya da simgeye yeniden tıklamak kaydı bitirir. Windows 10 sürüm 2004’ten itibaren çubuk ve çerçeve videoda görünmez. Her şey bu bilgisayarda Windows’un araçlarıyla işlenir; Windows Server’da ve N sürümlerinde **Media Foundation** gerekir, GIF onsuz da çalışır.

**GirAncora neler yapabilir?** menüde **Yardım** altında ve aramada: tüm işlevler konulara göre, her biri resimli, **Dene** ve **Dock’a ekle** düğmeleriyle.

**Kendi sağ tık menüleriniz**: **Ayarlar** > **Kullanım** altında ya da menüdeki bir girdiye sağ tıklayarak nelerin üstte duracağını, nelerin **Daha fazla** altına gideceğini seçersiniz.

**Ekran görüntüsü** (Ctrl+Alt+Shift+S) bir alanı, bir pencereyi, bir monitörü ya da **Kaydırmalı uzun pencere** ile uzun içerikleri yakalar, isterseniz gecikmeyle. Görüntü hemen panodadır. Küçük önizleme düzenlemeye götürür: **Ok**, **Çerçeve**, **Fosforlu kalem**, **Metin**, **Numara**, **Pikselle**, **Karart** ve **Kırp**. **Sabitle** resmi küçük bir pencere olarak önde tutar. Her şey bilgisayarınızda kalır.

**Ekrandan QR kodu**: bir alan çizin, içerik görünür. Bağlantılar yalnızca tıkladığınızda açılır.

**Zaman takibi**: simgeye tıklayınca projeleriniz halkada görünür, bir projeye tıklayınca süre başlar, bir kez daha tıklayınca durur. Çalışan süre, müşteri adı olmadan ortada görünür. Moladan sonra GirAncora bunun sayılıp sayılmayacağını sorar. **Genel bakış** altında süre ekler, gün, hafta ve ayı görür ve isterseniz logo, tutar ve imza alanlarıyla PDF çizelge oluşturursunuz. Hiçbir şey kendiliğinden kaydedilmez. Her şey bu bilgisayarda kalır; birden çok bilgisayar için ortak bir klasör seçersiniz.

**Tara** tarayıcıdan sayfaları alır, besleyiciden birden çoğunu da, düzeltir, koyu kenarları keser ve klasörünüze aranabilir metinli bir PDF kaydeder. **PDF doldur** bir PDF’e metin, onay, çarpı ve imzanızı koyar ve yeni dosya olarak kaydeder; dijital imza değildir. **Yazdırma işleri** tüm yazıcıların kuyruklarını gösterir ve takılan işleri iptal eder. **Dock’u yazdır** dock’larınızdan simgeli ve kısayollu bir poster yapar. Her şey bilgisayarınızda kalır.

**Disk durumu** disklerinizin durumunu trafik ışığıyla gösterir: sıcaklık, çalışma saati, yıpranma, bozuk noktalar ve geçmiş; ayrıca testler vardır. Diskler yalnızca yöneticilere yanıt verir, bu yüzden Windows sorar. İsterseniz bir Windows görevi her gün denetler ve bir disk kötüleşirse GirAncora uyarır. Değerleri birlikte gelen smartctl (smartmontools, GPLv2) okur. **DNS ve ping** seçtiğiniz sunucudan DNS kayıtlarını sorgular ve bir bilgisayarın ne kadar hızlı yanıt verdiğini gösterir.

**Haberler** RSS beslemelerinizdeki yeni haberleri simgede sayar; tıklama listeyi gösterir. **Su seviyesi** Alman su yollarında seçtiğiniz ölçüm noktasını, örneğin Ren üzerindeki Köln’ü, simgede gösterir. **Resmî uyarılar (Almanya)** Almanya’daki yerinizde tehlikeleri bildirir; NINA uygulamasındaki uyarıların aynısıdır. Hangisinin sizi ilgilendirdiğini bilgisayarınız kendisi hesaplar, yeriniz dışarı çıkmaz. Web sayfaları ayrı pencerede açılabilir: bağlantıya sağ tık, diğer özellikler.

**Sunum saati** sunum yaparken kalan süreyi küçük gösterir, sarı ve kırmızı olur; ekran paylaşırken onu yalnızca siz görürsünüz. **Büyük saat** bir monitörü saat, tarih ve sıradaki randevuyla doldurur. **Hoparlör ve kamerayı dene** solda ve sağda ses çalar, kamera görüntüsünü gösterir. **Gözleri koru** şiddeti ayarlanabilen bir gece ışığı getirir ve isterseniz her 20 dakikada göz molası hatırlatır. **Klavye ve fareyi temizle** ekranı karartır ve girişi 30 saniyeden iki dakikaya kadar kilitler.

Mola için: **Çemberde yılan**, **Mayın tarlası**, dock simgelerinizle **Eşleri bul** ve **Solitaire**. **Zar** 4 ile 100 yüzlü en çok altı zar atar, **Şans çarkı** önerileriniz arasında eşit şansla karar verir. Rekorlar bilgisayarınızda kalır. Şirketler bu alanı ilkeyle kapatabilir.

## Hava durumu ve takvim

İkisini de **Ekle > Mini araçlar** altından ekleyip **Ayarlar > Hava, takvim** bölümünde ayarlayın. Hava durumu tüm dünya için [MET Norway](https://api.met.no) verisidir. GirAncora etkinlikleri iCal bağlantılarından (Google, Outlook.com, Nextcloud ve diğerleri) ve çalıştığı sürece klasik Outlook'tan okur. İsterseniz önceden anımsatır ve Teams, Zoom, Meet, Webex için katılma düğmesi sunar. Başlıklar yalnızca farenin altında görünür.

**Ayarlar > Hava, takvim > Hatırlatıcılar** altında isteğe bağlı olarak: Alman meteoroloji servisinin resmî **şiddetli hava uyarıları** (yalnızca Almanya, düzey ayarlanabilir), 16 Alman eyaletinin **resmî tatilleri**, **okul tatilleri** ve .vcf dosyasından da alınabilen **doğum günleri**. Mini araçlardaki **geri sayım** bir tarihe kalan günleri sayar. GirAncora, Windows güncellemeler için yeniden başlamak istediğinde veya yedekleme sürücüsü uzun süredir takılmadığında da haber verebilir (sürücüye sağ tıkla).

**Aylık takvim** tüm ayı hafta numaraları, resmî tatiller, randevular ve izinle gösterir; ok bir haftaya daraltır. **İzin** devreden ve yarım günlerle kalan günleri sayar, köprü günleri önerir, yıllık görünüm yazdırır ve kopyalamanız için ofis dışı metnini on dört dilde yazar. **Ortak saat** farklı saat dilimlerinde herkese uyan zamanı gösterir. Bir diziye sağ tıklayıp **Bir saatte öner** ile belirli bir saatte önerilmesini sağlarsınız; yalnızca tıkladığınızda başlar.

## Yapışkan notlar

Notun sağ üstündeki düğme nerede duracağını belirler:

- **Yalnızca bu bilgisayarda**
- **Tüm bilgisayarlarda:** veri klasöründe. Not, aynı veri klasörünü kullanan her bilgisayarda görünür.
- **Nextcloud'da:** Notlar uygulamasında, “GirAncora” kategorisinde. Bu kategorideki notlar bilgisayarda ve telefonda görünür; diğer notlara dokunulmaz. Uygulama parolası kullanın; bilgisayarda şifreli saklanır.

Ağ olmadan yazmaya devam edebilirsiniz. Bir not aynı anda başka yerde değiştirildiyse sizin sürümünüz ayrı bir not olarak kalır.


## Görevler

**Görevler** simgesini **Ekle > Mini araçlar** altında eklersiniz. Bugün kaç görevin zamanı geldiğini gösterir ve açık görevleri halka olarak açar: bir tıklama görevi tamamlar.

- **Ekleme:** dock aramasında `+ Dişçi yarın 14:00`, görev penceresinde veya her yerde `Ctrl+Alt+Shift+T`.
- **Son tarih:** saatli veya saatsiz, istenirse yinelenen. GirAncora o saatte, saat yoksa 9.00'da anımsatır.
- **Listeler:** her biri yalnızca bu bilgisayarda, tüm bilgisayarlarınız için veri klasöründe veya Nextcloud ya da Synology gibi bir CalDAV sunucusunda durur.

**CalDAV bağlama:** takvimler **Ayarlar > Hava, takvim** altında, görev listeleri görev penceresindeki **Listeler** altında. Uygulama parolası kullanın; bilgisayarda şifreli saklanır. Etkinlikler yalnızca okunur. iCloud ile takvimler çalışır; Apple Anımsatıcılar'ı bu yolla sunmaz.


## Dokunma ve kalem

- **Kenardaki tutamaç:** **Ayarlar > Kullanım** altında ekran kenarında ince bir tutamaç gösterebilirsiniz. Dokunmak veya içeri çekmek dock’u orada açar; kenar boyunca kaydırarak yerini değiştirirsiniz. Yalnızca bu bilgisayar için geçerlidir ve tam ekran programlarda kaybolur.
- **Parmak için daha büyük:** İsterseniz dock parmakla kullanıldığında büyür, fareyle yeniden normale döner. Menü satırları da yükselir.
- **Çizim:** Not kâğıdının üstündeki kalem bir çizim alanı açar. Tablet kalemi basınca göre çizer, silgisi çizgileri siler. Metin eşitlense bile çizimler bu bilgisayarda kalır.
- **Kalem düğmesi:** Windows, kalemin ucundaki düğmeyle bir program açabilir (**Windows Ayarları > Bluetooth ve cihazlar > Kalem ve Windows Ink**). Orada GirAncora’yı seçin, dock açılır.
- **Kenardan kaydırma ve üç parmak hareketleri** Windows’a ayrılmıştır. Dokunmatik yüzeyde, Windows ayarlarından bir üç parmak hareketine dock’un kısayolunu atayabilirsiniz.

## Ekstralar

Noktalar hangi programların çalıştığını gösterir. **Ayarlar > Özellikler > Ekstralar** altında saat, tarih, pil, ağ, ses, pencere önizlemesi ve oyun kumandasını, **Kullanım** altında orta düğme basılıyken yapılan hareketi açabilirsiniz. Simgedeki sayılar açık pencereleri ve program pencere başlığına yazıyorsa okunmamış iletileri gösterir. Dokunma, kalem ve ekran okuyucular ayarsız çalışır.

**Özellikleri kapatma:** **Ayarlar > Özellikler** altında hava durumu veya pencere düzenleri gibi bütün alanları kapatırsınız. Dock’tan, menülerden ve ayarlardan kaybolurlar; hiçbir şey silinmez.

**Biçimler:** **Ayarlar > Yerleşim** altında daire, oval, sarmal, yarım daire veya Cover Flow seçersiniz. Yarım dairenin düz kenarı ekran kenarına oturur. Cover Flow’da fare tekerleği, ok tuşları veya sürükleme ile gezinirsiniz, tek tık hemen başlatır; Shift basılıyken simge taşırsınız.

**Simge paketleri ve hareketli arka plan:** **Ayarlar > Görünüm** altında tüm programlar aynı tarzda simge alabilir: çizgiler, renkli ve düz, cam veya piksel. Kendi seçtiğiniz simgeler olduğu gibi kalır. Arka plan renk geçişi, yıldızlar, dalgalar veya neon ızgara olarak hareket edebilir. Pilde, tam ekran programlarda, dock örtülüyken ve bir dakika işlem yapılmadığında durur.

**Sistemin tarzında simgeler:** Geri dönüşüm kutusu, notlar ve çizilmiş diğer tüm simgeler tasarıma uyar: Windows 1.0 ve Mac OS’tan BeOS ve neona kadar. Programların da böyle görünsün istiyorsan simgeler için **Tasarıma uygun** seç. Tarayıcı, posta, tablo, klasör ve dosyalar türlerinin işaretini, diğerleri baş harfini gösterir. **Gelişmiş** altında sabit bir tarz seçebilir ve simgeleri PNG ve ICO olarak kaydedebilirsin. Hepsi baştan çizildi, üreticilerin resimlerini içermez.

**Kılavuz:** Ortaya sağ tıklayın, **Yardım > Kılavuz…**, veya dock açıkken `F1`. İnternet olmadan çalışır ve içinde arama yapılabilir. Ayarlarda `F1` ilgili bölümü açar.

## Renkler ve okunabilirlik

**Ayarlar > Görünüm** altında 135 tasarımdan birini seçin; Windows 11 cam, Windows 7 Aero, Windows XP Luna ile Royale, Longhorn, Windows 3.1'den Amiga'ya klasikler ve macOS benzeri bunların arasındadır. Açık/koyu mod, vurgu rengi ve karşıtlık temaları Windows'tan alınır. Dock açılırken arkasındaki renkleri denetler (yalnızca bellekte, hiçbir şey kaydedilmez) ve zor görünen metin ile simgelerin arkasına bir zemin koyar. Saydamlık %0 ile %100 arasında ayarlanabilir.

Ayrıca Linux ve Unix görünümleri (GNOME, KDE, COSMIC, CDE, IRIX), başka klasikler ve ahşap, deri, kâğıt, pirinç, plak veya tüplü monitör gibi malzemeler var. **Pencereler ve menüler de uyum sağlar:** başlık çubuğu, düğmeler, kutular ve alanlar tasarımın dönemindeki gibi görünür. Alıştığın gibi kalsınlar istiyorsan **Pencereler ve menüler modern kalsın** seçeneğini aç. Her şey baştan çizildi, üreticilerin resim veya logolarını içermez.

Diğer tasarımlar yerleri (gece Köln, Hamburg, Berlin, Münih, Frankfurt, Londra, Paris, New York, Tokyo ve Sidney, Kuzey Denizi, Alpler, kuzey ışıkları), eşyaları (çevirmeli telefon, mercek, hız göstergesi, dart tahtası, pizza), sanatı (mozaik, çizgi roman, art deco, teknik çizim) ve Onur’dan yılbaşına kutlamaları gösterir.

Galerideki **Zaman yolculuğu** bir sürgüyle 1981’ten bugüne götürür; dock her tasarımı hemen gösterir. **Ayarlar > Animasyonlar** altında açılış resmi, tasarım değişiminde yumuşak geçiş ve işaretçinin altında sallanan, zıplayan veya dönen simgeler ekleyebilirsin. Açılış melodisi **Ayarlar > Görünüm > Ortam** altındadır. Bunların hepsi başlangıçta kapalıdır.

**Ayarlar** içinde **Genel bakış** sayfası en üsttedir: sık kullandıkların, son değiştirdiğin ayarlar ve varsayılandan farklı olan her şey. Bir ayara sağ tıklayarak onu sık kullanılanlara ekler veya yalnızca onu sıfırlarsın. **Dock üzerinde gör** ile Tamam’a basmadan önce öncesini ve sonrasını karşılaştırırsın.

Galeride **Yeni tasarım** ile kendi tasarımını oluşturursun: var olan birini şablon alıp renkleri, kenarlığı, parlaklığı ve simgelerin şeklini (daire, yuvarlatılmış, kare) değiştir. Dock her değişikliği hemen gösterir. Kendi tasarımların `.girdesign` dosyası olarak paylaşılabilir; içinde yalnızca ad, sayılar ve renkler bulunur. **Gönder** ile tasarımını [girancora.itm.ovh](https://girancora.itm.ovh/en/designs) için önerirsin; onaydan sonra orada görünür ve başkaları indirebilir.

**Ayarlar > Görünüm > Ortam** altında dock geceleri tasarımını değiştirir (gün batımından sonra, sabit saatlerde veya Windows ile birlikte), istersen her monitörün duvar kâğıdını da. Hafif sesleri ve karnaval, Paskalya, Cadılar Bayramı veya Noel gibi günler için süsleri de orada açarsın. Başlangıçta hepsi kapalıdır.

**Animasyonlar** sayfasında dock’un nasıl açılacağını (**Sarmal**, **Kart yelpazesi**, **Kamera diyaframı** ya da **Tasarıma uygun**), nasıl kapanacağını, tıklayınca ne olacağını ve bir dock’tan diğerine nasıl geçileceğini seçersiniz. Windows’ta animasyonlar kapalıysa her şey sabit kalır.

Yılbaşı gecesi orta kısım son bir saatte geri sayar, gece yarısı kısa bir havai fişek gösterisi olur; tam ekran film veya oyunun üstüne asla gelmez. Kapatmak için: **Ortam** > **Mevsimler ve özel günler**.

## Diller

Almanca, İngilizce, İtalyanca, İspanyolca, Portekizce, Türkçe, Fransızca, Felemenkçe, Lehçe, Ukraynaca, Danca, İsveççe, Norveççe ve Kölsch. Son yedisi yeni ve henüz anadili konuşanlarca denetlenmedi; kılavuz orada İngilizce, Kölsch için Almanca görünür. GirAncora Windows dilini kullanır; **Ayarlar > Görünüm** bölümünden değiştirebilirsiniz. Diğer tüm dillerde İngilizce gösterilir.

## Veriler

Öğeler ve ayarlar `%APPDATA%\GirAncora` klasöründedir. EXE'nin yanında `Data` adlı bir klasör varsa her şey orada tutulur (taşınabilir). **Veriler ve yedekleme** altında veri klasörünü örneğin OneDrive'a taşıyarak dock'u birden çok bilgisayarda paylaşabilir, her şeyi bir dosyaya aktarabilir ve son 5 otomatik yedekten birini geri yükleyebilirsiniz.

Merkezin sağ tıklama menüsündeki **Geçmiş**, son 20 değişikliği resim ve açıklamayla gösterir. Bir tıklama, önceki bir durumu simgeleriyle birlikte geri getirir. Kısa sürede art arda yapılan değişiklikler tek sayılır. Geçmiş bu bilgisayarda kalır.

## İnternet

GirAncora yalnızca izninizle günde bir kez GitHub'a yeni sürüm olup olmadığını sorar. Kendiliğinden bir şey kurmaz ve kullanım verisi göndermez. Yine yalnızca izninizle, Avrupa Merkez Bankası döviz kurlarını günde bir kez indirir. Hava durumu için, yalnızca açarsanız, yaklaşık 1 km'ye yuvarlanan konumunuz MET Norway'e gönderilir. Takvimler yalnızca girdiğiniz adreslerden istenir.

CalDAV sunucuları ve Nextcloud; görevleri, randevuları ve notları yalnızca sen kurarsan alır. GirAncora, erişilebilirliği göstermek için dock'taki sunuculara ve ağ paylaşımlarına kısaca bağlanır; bu, her öğe için ve **Ayarlar > Özellikler** altında kapatılabilir.

Açarsan, şiddetli hava uyarıları için yaklaşık 1 km'ye yuvarlanmış konumun Alman meteoroloji servisine, okul tatilleri için eyalet openholidaysapi.org'a gönderilir.

**GitHub** halkası yalnızca girdiğin projeleri ve yalnızca açtığında sorgular.

Açıldığında **İnternet hızı** GitHub’a, **Polen (Almanya)** ve **Yağmur radarı (Almanya)** Alman meteoroloji servisine, **Döviz kurları** Avrupa Merkez Bankası’na, **Başka yerlerde hava** MET Norway’e bağlanır.

**İnternet radyosu** seçilen istasyonu doğrudan sunucusundan yükler; **FRITZ!Box**, **OBS Studio** ve **duyurular** yalnızca orada girilen adreste sorgulanır. Kargolar, yollar ve web aramaları yalnızca tarayıcıda bir sayfa açar. Kendi bağlantılar listesi, GirAncora’nın başlangıçtan beri bağlandığı her adresi gösterir.

Kendi tasarımını **göndermek**, tıklamandan sonra girancora.itm.ovh adresine şunları iletir: tasarımın adı, renkleri ve biçimleri, küçük bir resmi ve yazarsan adın. GirAncora bunun dışında bu siteyle hiç bağlantı kurmaz.

## Kuruluşlar için

Yöneticiler dock'ları, ayarları ve kısıtlamaları Grup İlkesi veya bir dosyayla belirleyebilir: [yöneticiler için kılavuz, İngilizce](https://github.com/itmkoeln/GirAncora/blob/master/ADMIN.en.md).

## Sorun bildirme

Dock'un ortasına sağ tıklayın, **Yardım > Sorun bildir…**. Raporu önce görür ve [forma](https://github.com/itmkoeln/GirAncora/issues/new?template=fehler.yml) kendiniz yapıştırırsınız.

## Derleme

`GirAncora.slnx` dosyasını Visual Studio 2026'da açın (**.NET masaüstü geliştirme** iş yükü) ve F5'e basın. .NET 10 için, Visual Studio 18.12'den itibaren .NET 11 için de derlenir.

## Yeni sürüm yayımlama

Değişiklikleri `CHANGELOG.md` dosyasına yazın, ardından bir etiket gönderin. GitHub EXE dosyalarını derler, Windows'ta tüm dillerde sınar ve [GirAncora-Releases](https://github.com/itmkoeln/GirAncora-Releases/releases) deposuna koyar. Bunun için geçerli bir `RELEASES_TOKEN` gizli değeri gerekir.

```
git tag v1.24.0
git push origin v1.24.0
```

## Çeviri

Metinler `GirAncora/Texte/Strings*.resx` dosyalarındadır. Bir dilde metin eksikse GitHub'daki derleme başarısız olur.

## Lisans

MIT, bkz. [LICENSE.txt](LICENSE.txt). İçerilen bileşenlerin bildirimleri gerçekten kullanılan .NET paketlerinden oluşturulur; programda **Hakkında ve lisanslar** altında ve her sürümde `THIRD-PARTY-NOTICES.txt` olarak bulunur.

© 2026 Thomas Müller (itm)
