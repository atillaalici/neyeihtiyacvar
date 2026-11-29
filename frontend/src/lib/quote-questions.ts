// Hizmet grubu soru kataloğu. C hizmetine özel sorular önce değerlendirilir.
export type Question = {
  title: string;
  options: string[];
  multiple?: boolean;
};


const groupQuestions: Record<string, Question> = {
  "El Sanatları ve Kişiye Özel Tasarım": {
    "title": "Nasıl bir özel tasarım istiyorsunuz?",
    "options": [
      "Kişiye özel üretim",
      "Mevcut ürünü özelleştirme",
      "Onarım veya yenileme",
      "Tasarım danışmanlığı"
    ]
  },
  "Giyim, Tekstil ve Kişisel Ürünler": {
    "title": "Hangi ürünlerle ilgileniyorsunuz?",
    "options": [
      "Giyim",
      "Ayakkabı ve çanta",
      "Aksesuar",
      "Ev tekstili"
    ],
    "multiple": true
  },
  "Yakacak, Yakıt ve Tüp Bayileri": {
    "title": "Hangi ürüne ihtiyacınız var?",
    "options": [
      "Odun veya kömür",
      "Tüp gaz",
      "Yakıt",
      "Diğer yakacak"
    ]
  },
  "Yapı, Elektrik ve Hırdavat Ürünleri": {
    "title": "Hangi tür ürün arıyorsunuz?",
    "options": [
      "Elektrik ve aydınlatma",
      "Hırdavat ve el aletleri",
      "Yapı malzemeleri",
      "Tesisat malzemeleri"
    ],
    "multiple": true
  },
  "Bahçe Bakımı ve Peyzaj": {
    "title": "Bahçenizde hangi işlemler yapılacak?",
    "options": [
      "Çim ve bitki bakımı",
      "Budama",
      "Peyzaj düzenleme",
      "Toprak ve gübreleme"
    ],
    "multiple": true
  },
  "Çit, Duvar ve Dış Mekân Yapıları": {
    "title": "Hangi dış mekân yapısına ihtiyacınız var?",
    "options": [
      "Çit veya korkuluk",
      "Bahçe duvarı",
      "Pergola veya kamelya",
      "Onarım ve yenileme"
    ],
    "multiple": true
  },
  "Dış Alan Bakımı ve Düzenleme": {
    "title": "Dış alanda ne yapılmasını istiyorsunuz?",
    "options": [
      "Temizlik",
      "Düzenleme",
      "Bakım",
      "Keşif ve değerlendirme"
    ],
    "multiple": true
  },
  "Sulama ve Bahçe Sistemleri": {
    "title": "Sulama sistemi için neye ihtiyacınız var?",
    "options": [
      "Yeni sistem kurulumu",
      "Arıza onarımı",
      "Bakım",
      "Sistem genişletme"
    ],
    "multiple": true
  },
  "Mesleki, Teknoloji ve Sürücü Eğitimi": {
    "title": "Eğitimi nasıl almak istiyorsunuz?",
    "options": [
      "Bire bir",
      "Grup eğitimi",
      "Çevrim içi",
      "Kurumda yüz yüze"
    ]
  },
  "Okul Dersleri ve Sınav Hazırlığı": {
    "title": "Ders desteğini nasıl almak istiyorsunuz?",
    "options": [
      "Bire bir",
      "Grup dersi",
      "Çevrim içi",
      "Yüz yüze"
    ]
  },
  "Sanat, Müzik ve Spor Dersleri": {
    "title": "Dersleri nasıl almak istiyorsunuz?",
    "options": [
      "Bire bir",
      "Grup dersi",
      "Çevrim içi",
      "Yüz yüze"
    ]
  },
  "Yabancı Dil ve Çeviri Eğitimi": {
    "title": "Eğitimin öncelikli amacı nedir?",
    "options": [
      "Konuşma pratiği",
      "Sınav hazırlığı",
      "İş veya akademik kullanım",
      "Genel öğrenme"
    ]
  },
  "Aydınlatma ve Akıllı Elektrik": {
    "title": "Hangi elektrik uygulamalarına ihtiyacınız var?",
    "options": [
      "Aydınlatma kurulumu",
      "Akıllı kontrol",
      "Arıza ve onarım",
      "Mevcut sistemi yenileme"
    ],
    "multiple": true
  },
  "Elektrik Tesisatı ve Arıza": {
    "title": "Elektrik tesisatında hangi işlemler gerekli?",
    "options": [
      "Arıza tespiti",
      "Yeni tesisat",
      "Priz veya anahtar",
      "Pano ve sigorta"
    ],
    "multiple": true
  },
  "Güneş Enerjisi ve Enerji Yönetimi": {
    "title": "Enerji sistemi için hangi desteğe ihtiyacınız var?",
    "options": [
      "Yeni kurulum",
      "Projelendirme",
      "Bakım ve arıza",
      "Verimlilik analizi"
    ],
    "multiple": true
  },
  "Yüksek Gerilim, Trafo ve Şebeke": {
    "title": "Hangi teknik hizmete ihtiyacınız var?",
    "options": [
      "Proje ve mühendislik",
      "Kurulum",
      "Test ve ölçüm",
      "Bakım ve onarım"
    ],
    "multiple": true
  },
  "Emlak Satış, Kiralama ve Danışmanlık": {
    "title": "Gayrimenkul konusunda amacınız nedir?",
    "options": [
      "Satın alma",
      "Satış",
      "Kiralama",
      "Danışmanlık"
    ]
  },
  "Mimari, Harita ve Gayrimenkul Değerleme": {
    "title": "Hangi çalışmaya ihtiyacınız var?",
    "options": [
      "Mimari proje",
      "Harita ve ölçüm",
      "Değerleme",
      "Teknik danışmanlık"
    ],
    "multiple": true
  },
  "Otel, Pansiyon ve Günlük Konaklama": {
    "title": "Hangi konaklama tipini tercih ediyorsunuz?",
    "options": [
      "Otel",
      "Pansiyon",
      "Günlük konaklama",
      "Henüz karar vermedim"
    ]
  },
  "Turizm, Gezi ve Seyahat Hizmetleri": {
    "title": "Hangi seyahat desteğini arıyorsunuz?",
    "options": [
      "Gezi ve tur",
      "Ulaşım",
      "Konaklama organizasyonu",
      "Seyahat danışmanlığı"
    ],
    "multiple": true
  },
  "Güzellik, Cilt ve Kozmetik Uygulamaları": {
    "title": "Hangi bakım alanlarıyla ilgileniyorsunuz?",
    "options": [
      "Cilt bakımı",
      "Kozmetik uygulama",
      "El ve tırnak bakımı",
      "Danışmanlık"
    ],
    "multiple": true
  },
  "Kuaför, Berber ve Saç Bakımı": {
    "title": "Hangi saç bakım hizmetlerini istiyorsunuz?",
    "options": [
      "Kesim",
      "Boya veya renklendirme",
      "Şekillendirme",
      "Bakım ve onarım"
    ],
    "multiple": true
  },
  "Masaj, Spa ve Wellness": {
    "title": "Hangi hizmetle ilgileniyorsunuz?",
    "options": [
      "Masaj",
      "Spa ve rahatlama",
      "Cilt ve vücut bakımı",
      "Paket program"
    ],
    "multiple": true
  },
  "Spor, Fitness ve Bireysel Antrenman": {
    "title": "Nasıl bir antrenman desteği istiyorsunuz?",
    "options": [
      "Bireysel antrenman",
      "Grup dersi",
      "Program hazırlama",
      "Çevrim içi takip"
    ],
    "multiple": true
  },
  "Ev Dekorasyonu ve Özel Ahşap İşleri": {
    "title": "Hangi dekorasyon çalışmalarını istiyorsunuz?",
    "options": [
      "Özel ahşap üretim",
      "Dekoratif uygulama",
      "Montaj",
      "Onarım ve yenileme"
    ],
    "multiple": true
  },
  "Kapı, Pencere, Cam ve Doğrama": {
    "title": "Hangi işlemlere ihtiyacınız var?",
    "options": [
      "Yeni üretim ve montaj",
      "Cam değişimi",
      "Tamir ve ayar",
      "Ölçü ve keşif"
    ],
    "multiple": true
  },
  "Mobilya İmalatı ve Marangozluk": {
    "title": "Mobilya için hangi hizmeti arıyorsunuz?",
    "options": [
      "Özel ölçü imalat",
      "Tasarım",
      "Montaj",
      "Onarım"
    ],
    "multiple": true
  },
  "Mobilya Montaj, Tamir ve Döşeme": {
    "title": "Mobilyada hangi işlemler gerekli?",
    "options": [
      "Montaj",
      "Tamir",
      "Döşeme yenileme",
      "Sökme ve taşıma hazırlığı"
    ],
    "multiple": true
  },
  "Depolama, Paketleme ve Lojistik Destek": {
    "title": "Hangi lojistik desteğe ihtiyacınız var?",
    "options": [
      "Depolama",
      "Paketleme",
      "Yükleme ve boşaltma",
      "Sevkiyat planlama"
    ],
    "multiple": true
  },
  "Evden Eve ve Ofis Nakliyat": {
    "title": "Taşınma kapsamında hangi hizmetler gerekli?",
    "options": [
      "Paketleme",
      "Sökme ve montaj",
      "Asansörlü taşıma",
      "Yükleme ve taşıma"
    ],
    "multiple": true
  },
  "Kurye, Kargo ve Paket Teslimatı": {
    "title": "Gönderiniz için hangi hizmet gerekli?",
    "options": [
      "Aynı gün teslimat",
      "Şehir içi kurye",
      "Şehirler arası gönderi",
      "Özel teslimat"
    ]
  },
  "Yük, Eşya ve Özel Taşımacılık": {
    "title": "Taşıma için hangi desteğe ihtiyacınız var?",
    "options": [
      "Araç ve taşıma",
      "Yükleme ve boşaltma",
      "Özel ekipman",
      "Paketleme ve sabitleme"
    ],
    "multiple": true
  },
  "Düğün, Nişan ve Özel Gün Organizasyonu": {
    "title": "Etkinlik için hangi hizmetleri istiyorsunuz?",
    "options": [
      "Mekân ve süsleme",
      "İkram",
      "Müzik ve eğlence",
      "Fotoğraf ve video"
    ],
    "multiple": true
  },
  "Fotoğraf, Video ve Etkinlik Ekipmanları": {
    "title": "Hangi hizmetlere ihtiyacınız var?",
    "options": [
      "Fotoğraf çekimi",
      "Video çekimi",
      "Ekipman kiralama",
      "Kurgu ve düzenleme"
    ],
    "multiple": true
  },
  "Kurumsal Etkinlik, Fuar ve Organizasyon": {
    "title": "Organizasyonun hangi bölümlerinde destek gerekiyor?",
    "options": [
      "Planlama",
      "Mekân ve stant",
      "Teknik ekipman",
      "Karşılama ve koordinasyon"
    ],
    "multiple": true
  },
  "Ses, Sahne, Müzik ve Eğlence": {
    "title": "Etkinlikte hangi hizmetler gerekli?",
    "options": [
      "Ses sistemi",
      "Işık ve sahne",
      "Canlı müzik",
      "DJ ve eğlence"
    ],
    "multiple": true
  },
  "Kaporta, Boya, Lastik ve Jant": {
    "title": "Araçta hangi işlemler gerekli?",
    "options": [
      "Kaporta",
      "Boya",
      "Lastik",
      "Jant"
    ],
    "multiple": true
  },
  "Oto Elektrik, Elektronik ve Donanım": {
    "title": "Araçta hangi sistemle ilgili işlem gerekli?",
    "options": [
      "Elektrik arızası",
      "Elektronik teşhis",
      "Aksesuar montajı",
      "Akü ve şarj sistemi"
    ],
    "multiple": true
  },
  "Oto Motor, Mekanik ve Periyodik Bakım": {
    "title": "Araç için hangi hizmetler gerekli?",
    "options": [
      "Periyodik bakım",
      "Motor onarımı",
      "Mekanik arıza",
      "Kontrol ve teşhis"
    ],
    "multiple": true
  },
  "Oto Yıkama, Ekspertiz ve Yol Yardım": {
    "title": "Araç için hangi desteğe ihtiyacınız var?",
    "options": [
      "Yıkama ve detaylı temizlik",
      "Ekspertiz",
      "Yol yardım",
      "Yerinde servis"
    ],
    "multiple": true
  },
  "Hukuk, Muhasebe ve Finans": {
    "title": "Hangi profesyonel desteğe ihtiyacınız var?",
    "options": [
      "Hukuki danışmanlık",
      "Muhasebe ve vergi",
      "Finansal danışmanlık",
      "Belge ve işlem takibi"
    ],
    "multiple": true
  },
  "İnsan Kaynakları, Yönetim ve İşletme": {
    "title": "İşletmeniz için hangi desteği arıyorsunuz?",
    "options": [
      "İnsan kaynakları",
      "Süreç yönetimi",
      "İşletme danışmanlığı",
      "Eğitim ve organizasyon"
    ],
    "multiple": true
  },
  "İSG, Kalite, Belgelendirme ve Mevzuat": {
    "title": "Hangi uyum hizmetleri gerekli?",
    "options": [
      "İş sağlığı ve güvenliği",
      "Kalite yönetimi",
      "Belgelendirme",
      "Mevzuat danışmanlığı"
    ],
    "multiple": true
  },
  "Mühendislik, Proje ve Kurumsal Destek": {
    "title": "Hangi teknik desteğe ihtiyacınız var?",
    "options": [
      "Projelendirme",
      "Mühendislik hesabı",
      "Teknik raporlama",
      "Saha danışmanlığı"
    ],
    "multiple": true
  },
  "Evde Hasta, Yaşlı ve Çocuk Bakımı": {
    "title": "Hangi bakım desteğini arıyorsunuz?",
    "options": [
      "Hasta bakımı",
      "Yaşlı bakımı",
      "Çocuk bakımı",
      "Günlük destek"
    ],
    "multiple": true
  },
  "Fizyoterapi, Rehabilitasyon ve Terapi": {
    "title": "Hizmeti nasıl almak istiyorsunuz?",
    "options": [
      "Merkezde seans",
      "Evde hizmet",
      "Uzaktan görüşme",
      "Ön değerlendirme"
    ]
  },
  "Psikoloji, Beslenme ve Yaşam Danışmanlığı": {
    "title": "Danışmanlığı nasıl almak istiyorsunuz?",
    "options": [
      "Yüz yüze",
      "Çevrim içi",
      "Bireysel",
      "Aile veya grup"
    ],
    "multiple": true
  },
  "Sağlık Kurumları ve Tıbbi Hizmetler": {
    "title": "Hangi hizmet türünü arıyorsunuz?",
    "options": [
      "Muayene",
      "Tetkik ve değerlendirme",
      "Tedavi veya uygulama",
      "Bilgilendirme ve danışma"
    ]
  },
  "İş Makinesi, Ağır Ekipman ve Kiralama": {
    "title": "Makine desteğini nasıl almak istiyorsunuz?",
    "options": [
      "Operatörlü kiralama",
      "Operatörsüz kiralama",
      "Nakliye",
      "Teknik destek"
    ],
    "multiple": true
  },
  "Makine, Otomasyon ve Endüstriyel Bakım": {
    "title": "Hangi endüstriyel işlemler gerekli?",
    "options": [
      "Kurulum",
      "Bakım ve onarım",
      "Otomasyon",
      "Test ve devreye alma"
    ],
    "multiple": true
  },
  "Metal İşleme, Kaynak ve CNC": {
    "title": "Hangi üretim işlemlerini istiyorsunuz?",
    "options": [
      "Kaynak",
      "CNC işleme",
      "Kesim ve büküm",
      "Montaj"
    ],
    "multiple": true
  },
  "Prototip, 3D Baskı ve Özel Üretim": {
    "title": "Hangi üretim aşamalarında destek gerekiyor?",
    "options": [
      "Tasarım ve modelleme",
      "Prototip",
      "3D baskı",
      "Seri üretime hazırlık"
    ],
    "multiple": true
  },
  "Çatı, Yalıtım ve Yapı Sistemleri": {
    "title": "Yapıda hangi işlemler gerekli?",
    "options": [
      "Çatı uygulaması",
      "Su yalıtımı",
      "Isı yalıtımı",
      "Onarım ve bakım"
    ],
    "multiple": true
  },
  "İnşaat, Beton ve Hafriyat": {
    "title": "Hangi inşaat işleri gerekli?",
    "options": [
      "Hafriyat",
      "Beton işleri",
      "Kaba inşaat",
      "Keşif ve planlama"
    ],
    "multiple": true
  },
  "Tadilat, Boya ve İç Mekân": {
    "title": "Hangi tadilat işleri yapılacak?",
    "options": [
      "Boya",
      "Alçı ve sıva",
      "Bölme veya yenileme",
      "Genel tadilat"
    ],
    "multiple": true
  },
  "Zemin, Seramik ve Kaplama": {
    "title": "Hangi zemin uygulamalarını istiyorsunuz?",
    "options": [
      "Seramik",
      "Parke",
      "Şap ve tesviye",
      "Kaplama onarımı"
    ],
    "multiple": true
  },
  "Evcil Hayvan Bakımı, Eğitim ve Konaklama": {
    "title": "Evcil hayvanınız için hangi destek gerekli?",
    "options": [
      "Bakım",
      "Eğitim",
      "Konaklama",
      "Gezdirme"
    ],
    "multiple": true
  },
  "Hayvancılık, Arıcılık ve Yem Hizmetleri": {
    "title": "Hangi alanda destek arıyorsunuz?",
    "options": [
      "Hayvan bakımı",
      "Arıcılık",
      "Yem ve besleme",
      "İşletme danışmanlığı"
    ],
    "multiple": true
  },
  "Tarım, Ekim, Hasat ve Zirai Hizmetler": {
    "title": "Tarımda hangi işlemler gerekli?",
    "options": [
      "Toprak hazırlığı",
      "Ekim ve dikim",
      "Bakım ve ilaçlama",
      "Hasat"
    ],
    "multiple": true
  },
  "Veterinerlik ve Evcil Hayvan Sağlığı": {
    "title": "Hangi veterinerlik desteğine ihtiyacınız var?",
    "options": [
      "Muayene",
      "Aşı ve koruyucu bakım",
      "Tetkik",
      "Acil değerlendirme"
    ],
    "multiple": true
  },
  "Beyaz Eşya ve Küçük Ev Aletleri": {
    "title": "Cihaz için hangi işlem gerekli?",
    "options": [
      "Arıza tespiti",
      "Tamir",
      "Bakım",
      "Montaj"
    ],
    "multiple": true
  },
  "Bina ve Mekanik Sistem Servisleri": {
    "title": "Bina sisteminde hangi işlem gerekli?",
    "options": [
      "Arıza onarımı",
      "Periyodik bakım",
      "Kurulum",
      "Kontrol ve test"
    ],
    "multiple": true
  },
  "Elektronik, Telefon ve Bilgisayar Tamiri": {
    "title": "Cihaz için hangi işlem gerekli?",
    "options": [
      "Arıza tespiti",
      "Donanım onarımı",
      "Yazılım sorunu",
      "Bakım ve temizlik"
    ],
    "multiple": true
  },
  "Özel Cihaz ve Ekipman Onarımı": {
    "title": "Ekipman için hangi işlem gerekli?",
    "options": [
      "Arıza tespiti",
      "Parça değişimi",
      "Bakım",
      "Kalibrasyon ve test"
    ],
    "multiple": true
  },
  "Bilişim Altyapısı ve Siber Güvenlik": {
    "title": "Hangi bilişim desteğine ihtiyacınız var?",
    "options": [
      "Ağ ve sunucu kurulumu",
      "Siber güvenlik",
      "Bakım ve destek",
      "Yedekleme ve kurtarma"
    ],
    "multiple": true
  },
  "Dijital Pazarlama ve İçerik Yönetimi": {
    "title": "Hangi dijital hizmetleri istiyorsunuz?",
    "options": [
      "Sosyal medya",
      "Reklam yönetimi",
      "SEO",
      "İçerik üretimi"
    ],
    "multiple": true
  },
  "Grafik, Tasarım ve Dijital Üretim": {
    "title": "Hangi tasarım çalışmalarını istiyorsunuz?",
    "options": [
      "Logo ve kurumsal kimlik",
      "Basılı tasarım",
      "Dijital görsel",
      "Video ve animasyon"
    ],
    "multiple": true
  },
  "Web, Mobil Uygulama ve Yazılım": {
    "title": "Hangi yazılım hizmetlerini istiyorsunuz?",
    "options": [
      "Yeni geliştirme",
      "Mevcut sistemi güncelleme",
      "Hata giderme",
      "Bakım ve destek"
    ],
    "multiple": true
  },
  "Ev ve Mekân Temizliği": {
    "title": "Hangi temizlik işlemleri gerekli?",
    "options": [
      "Genel temizlik",
      "Detaylı temizlik",
      "Cam temizliği",
      "Taşınma öncesi veya sonrası"
    ],
    "multiple": true
  },
  "Halı, Koltuk ve Tekstil Temizliği": {
    "title": "Nelerin temizlenmesini istiyorsunuz?",
    "options": [
      "Halı",
      "Koltuk",
      "Yatak",
      "Perde ve diğer tekstil"
    ],
    "multiple": true
  },
  "İlaçlama, Dezenfeksiyon ve Çevre": {
    "title": "Hangi uygulamalara ihtiyacınız var?",
    "options": [
      "Haşere ilaçlama",
      "Dezenfeksiyon",
      "Koku giderme",
      "Çevre temizliği"
    ],
    "multiple": true
  },
  "İş Yeri ve Özel Alan Temizliği": {
    "title": "Hangi alanlar temizlenecek?",
    "options": [
      "Ofis",
      "Mağaza veya işletme",
      "Depo veya üretim alanı",
      "Özel kullanım alanı"
    ],
    "multiple": true
  },
  "Doğalgaz, Kombi ve Isıtma": {
    "title": "Isıtma sisteminde hangi işlem gerekli?",
    "options": [
      "Yeni kurulum",
      "Arıza onarımı",
      "Periyodik bakım",
      "Tesisat değişikliği"
    ],
    "multiple": true
  },
  "Klima, Havalandırma ve Soğutma": {
    "title": "İklimlendirme sisteminde hangi işlem gerekli?",
    "options": [
      "Montaj",
      "Arıza onarımı",
      "Bakım ve temizlik",
      "Sökme ve taşıma"
    ],
    "multiple": true
  },
  "Su Sistemleri, Havuz ve Pompalar": {
    "title": "Su sisteminde hangi işlem gerekli?",
    "options": [
      "Kurulum",
      "Bakım",
      "Arıza onarımı",
      "Temizlik ve kontrol"
    ],
    "multiple": true
  },
  "Su, Sıhhi Tesisat ve Kanalizasyon": {
    "title": "Tesisatta hangi işlemler gerekli?",
    "options": [
      "Su kaçağı tespiti",
      "Tıkanıklık açma",
      "Yeni tesisat",
      "Armatür ve parça değişimi"
    ],
    "multiple": true
  },
  "Catering ve Toplu Yemek": {
    "title": "Yemek hizmetini hangi amaçla istiyorsunuz?",
    "options": [
      "Özel etkinlik",
      "Kurumsal yemek",
      "Günlük toplu yemek",
      "Paket servis"
    ]
  },
  "Gıda Ürünleri ve Tedarik": {
    "title": "Hangi gıda ürünlerine ihtiyacınız var?",
    "options": [
      "Temel gıda",
      "Taze ürünler",
      "İçecekler",
      "Toplu veya kurumsal tedarik"
    ],
    "multiple": true
  },
  "Pastane, Tatlı ve Fırın Ürünleri": {
    "title": "Hangi ürünlerle ilgileniyorsunuz?",
    "options": [
      "Pasta",
      "Tatlı",
      "Ekmek ve unlu mamuller",
      "Özel sipariş"
    ],
    "multiple": true
  },
  "Restoran, Kafe ve Hazır Yemek": {
    "title": "Nasıl bir yemek hizmeti arıyorsunuz?",
    "options": [
      "Yerinde servis",
      "Paket servis",
      "Toplu sipariş",
      "Özel organizasyon"
    ]
  }
};

const normalize = (value: string) => value.trim().toLocaleLowerCase("tr-TR");
const questionsByGroup = new Map(
  Object.entries(groupQuestions).map(([name, question]) => [normalize(name), question]),
);

export function questionsFor(workName: string, serviceGroupName?: string): Question[] {
  const name = normalize(workName);
  if (name.includes("evden eve") && name.includes("nakliy")) {
    return [
      {
        title: "Taşınma hizmetinizde nelere ihtiyacınız var?",
        multiple: true,
        options: [
          "Paketleme ve ambalajlama",
          "Mobilya sökme ve montaj",
          "Asansörlü taşıma",
          "Taşıma ve yükleme",
        ],
      },
    ];
  }

  if (name.includes("klima") && name.includes("montaj")) {
    return [
      {
        title: "Nasıl bir hizmete ihtiyacınız var?",
        options: [
          "Yalnızca klima montajı",
          "Klima temini ve montajı",
          "Henüz karar vermedim",
        ],
      },
      {
        title: "Kaç adet klima için hizmet istiyorsunuz?",
        options: ["1 adet", "2 adet", "3 adet", "4 veya daha fazla"],
      },
    ];
  }

  if (name.includes("avize") && name.includes("montaj")) {
    return [
      {
        title: "Nasıl bir hizmete ihtiyacınız var?",
        options: [
          "Yalnızca avize montajı",
          "Avize temini ve montajı",
          "Henüz karar vermedim",
        ],
      },
      {
        title: "Kaç adet avize monte edilecek?",
        options: ["1 adet", "2 adet", "3 adet", "4 veya daha fazla"],
      },
    ];
  }

  const groupQuestion = questionsByGroup.get(normalize(serviceGroupName ?? ""));
  if (groupQuestion) return [groupQuestion];

  return [{
    title: "Nasıl bir hizmete ihtiyacınız var?",
    options: ["Yalnızca hizmet", "Ürün temini ve hizmet", "Henüz karar vermedim"],
  }];
}
