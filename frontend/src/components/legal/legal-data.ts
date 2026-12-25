export const MEMBERSHIP_LEGAL_VERSION = "3.0";
export const MEMBERSHIP_LEGAL_EFFECTIVE_DATE = "26 Aralık 2026";

export const MEMBERSHIP_LEGAL_DOCUMENT_CODES = [
  "ucretli-isletme-uyeligi",
  "iptal-iade-politikasi",
  "teslimat-iade-sartlari",
  "on-bilgilendirme-formu",
] as const;

export type LegalSectionData = {
  title: string;
  paragraphs: string[];
};

export type LegalDocumentData = {
  slug: string;
  title: string;
  summary: string;
  sections: LegalSectionData[];
};

export const legalDocuments: LegalDocumentData[] = [
  {
    slug: "kullanim-kosullari",
    title: "Kullanım ve Üyelik Koşulları",
    summary: "Kullanıcı üyeliği, ihtiyaç oluşturma, eşleştirme, teklif, iletişim ve platform kullanım kuralları.",
    sections: [
      { title: "1. Taraflar ve Platform İşletmecisi", paragraphs: [
        "neyeihtiyacvar.com ve buna bağlı dijital hizmetler Atilla Alıcı – TEKNONET BİLGİSAYAR YAZILIM tarafından işletilmektedir. Bu metinde TEKNONET platform işletmecisini, Platform Neye İhtiyaç Var hizmetlerini, Kullanıcı ihtiyaç sahibi kişiyi, İşletme ise bağımsız hizmet sağlayıcıları ifade eder."
      ]},
      { title: "2. Platformun Amacı ve Rolü", paragraphs: [
        "Neye İhtiyaç Var; kullanıcıların ihtiyaçlarını oluşturabildiği, ihtiyaçlarına uygun bağımsız işletmeleri bulabildiği, teklif ve iletişim süreçlerini yürütebildiği dijital bir platformdur. TEKNONET, Kullanıcı ile İşletme arasındaki asıl hizmet bedelini tahsil etmez; Platform kapsamında İşletmelerden tahsil edilen bedeller, İşletmenin satın aldığı dijital üyelik, dijital vitrin ve ilgili platform hizmetlerine ilişkindir.",
        "Aksi açıkça belirtilmedikçe TEKNONET, Platformda listelenen bağımsız işletmeler tarafından sunulan mal veya hizmetlerin satıcısı ya da sağlayıcısı değildir. Hizmetin kapsamı, fiyatı, süresi ve ifa şartları esas olarak Kullanıcı ile ilgili İşletme arasında belirlenir. Bu hüküm TEKNONET'in mevzuattan doğan ve sözleşmeyle kaldırılamayacak yükümlülüklerini ortadan kaldırmaz."
      ]},
      { title: "3. Üyelik", paragraphs: [
        "Platformun bazı özellikleri üyelik gerektirebilir. Kullanıcı kayıt sırasında verdiği bilgilerin doğru, güncel ve kendisine ait olduğunu kabul eder. Başkasına ait kimlik veya iletişim bilgileriyle hesap oluşturulamaz. Hesap güvenliğinin korunması Kullanıcının sorumluluğundadır."
      ]},
      { title: "4. İhtiyaç Oluşturma", paragraphs: [
        "Kullanıcılar ürün veya hizmet ihtiyaçlarına ilişkin talep oluşturabilir. Talepler gerçeğe uygun olmalı; hukuka aykırı, yanıltıcı, tehdit edici, hakaret içeren veya üçüncü kişilerin haklarını ihlal eden içerik barındırmamalıdır.",
        "İhtiyaç açıklamalarına gereksiz kişisel veri, parola, finansal hesap bilgisi veya üçüncü kişilere ait hassas bilgiler eklenmemelidir."
      ]},
      { title: "5. Eşleştirme ve İşletme Önerileri", paragraphs: [
        "Platform; ihtiyaç türü, kategori, hizmet, konum, işletme bilgileri, değerlendirmeler ve diğer uygunluk ölçütlerinden yararlanarak İşletmeler önerebilir. Sıralama tek başına belirli bir işletmenin diğerlerinden daha kaliteli olduğu anlamına gelmez.",
        "Ücretli öne çıkarma, reklam veya sponsorlu sıralama kullanılırsa bunun Kullanıcı tarafından anlaşılabilir şekilde belirtilmesi esastır."
      ]},
      { title: "6. Teklifler ve İletişim", paragraphs: [
        "İşletmeler uygun ihtiyaçlara teklif verebilir. Tekliflerde fiyat, hizmet kapsamı ve şartların açık olması İşletmenin sorumluluğundadır. Tarafların iletişim bilgilerinin paylaşımı Platformun ilgili özelliği ve kişisel verilerin korunması kuralları çerçevesinde gerçekleştirilir."
      ]},
      { title: "7. İşletmelerin Bağımsızlığı", paragraphs: [
        "İşletmeler, aksi açıkça belirtilmedikçe TEKNONET'in çalışanı, şubesi, temsilcisi veya acentesi değildir. Gerekli ruhsat, izin, yetki ve mesleki yeterliliklerin bulunmasından ilgili İşletme sorumludur."
      ]},
      { title: "8. Fiyat ve Ödeme", paragraphs: [
        "Kullanıcı ile İşletme arasındaki asıl hizmetin bedeli ve ödeme şartları ilgili taraflar arasında belirlenir. Neye İhtiyaç Var tarafından tahsil edilen veya tahsil edilecek işletme üyelik bedelleri, İşletmenin Platformdan satın aldığı dijital üyelik, dijital vitrin ve ilgili platform hizmetlerine ilişkindir; Kullanıcı ile İşletme arasındaki asıl hizmet bedelinin tahsili kapsamında değildir."
      ]},
      { title: "9. Değerlendirme ve Yorumlar", paragraphs: [
        "Değerlendirmelerin gerçek deneyime dayanması esastır. Sahte değerlendirme, manipülasyon, hakaret, tehdit, kişisel veri paylaşımı, reklam veya spam içerikleri yasaktır. Olumsuz olması tek başına bir yorumun kaldırılması nedeni değildir."
      ]},
      { title: "10. Yasaklanan Kullanımlar", paragraphs: [
        "Sahte hesap oluşturmak, dolandırıcılık yapmak, sistem güvenliğini ihlal etmeye çalışmak, izinsiz veri toplamak, spam göndermek, kişisel verileri hukuka aykırı paylaşmak ve Platformu suç teşkil eden faaliyetlerde kullanmak yasaktır."
      ]},
      { title: "11. Hesabın Kısıtlanması veya Kapatılması", paragraphs: [
        "Ciddi veya tekrarlanan kural ihlali, sahtecilik şüphesi, güvenlik riski veya hukuka aykırı kullanım durumlarında içerik kaldırılabilir, hesap özellikleri sınırlandırılabilir veya gerekli hallerde hesap kapatılabilir."
      ]},
      { title: "12. Platformun Kullanılabilirliği", paragraphs: [
        "TEKNONET Platformun güvenli ve kesintisiz çalışması için makul teknik ve idari tedbirleri alır. Bakım, güncelleme, altyapı arızası veya kontrol dışı olaylar nedeniyle geçici kesintiler meydana gelebilir."
      ]},
      { title: "13. Fikri Mülkiyet", paragraphs: [
        "Platform yazılımı, tasarımı, markası, logosu ve özgün içerikleri üzerindeki haklar ilgili hak sahiplerine aittir. Kullanıcı ve İşletmeler yükledikleri içeriklerin hukuka uygunluğundan ve gerekli kullanım haklarına sahip olmaktan sorumludur."
      ]},
      { title: "14. Kişisel Verilerin Korunması", paragraphs: [
        "Kişisel verilerin işlenmesine ilişkin ayrıntılar KVKK Aydınlatma Metni ve Gizlilik Politikası kapsamında açıklanır. Açık rıza gerektiren ayrı bir işlem bulunması halinde rıza ayrıca alınır."
      ]},
      { title: "15. Ticari Elektronik İletiler", paragraphs: [
        "Hesap, güvenlik, doğrulama ve işlem bildirimleri ile reklam ve pazarlama iletileri birbirinden ayrılır. Pazarlama amacıyla izin gereken iletiler için ilgili mevzuata uygun ayrıca izin süreçleri uygulanır."
      ]},
      { title: "16. Ücretli ve Premium Hizmetler", paragraphs: [
        "Platform, işletmelere yıllık dijital üyelik ve dijital vitrin paketleri ile ayrıca sunulması halinde öne çıkarma, reklam, görünürlük artırma ve benzeri ücretli hizmetler sağlayabilir. Ücretli bir hizmet alınmadan önce ilgili hizmetin kapsamı, bedeli ve uygulanabilir koşulları İşletmeye gösterilir; bu Kullanım ve Üyelik Koşulları tek başına herhangi bir ücretli hizmet satın alma yükümlülüğü doğurmaz."
      ]},
      // NIHV-HUKUK-GUNCELLEME-2026-09-23
      { title: "17. Kullanıcı ile İşletme Arasındaki Hukuki ve Ticari İlişki", paragraphs: [
        "Platform; Kullanıcı ile bağımsız İşletmelerin birbirini bulmasını, teklif ve iletişim süreçlerini kolaylaştıran dijital bir platform hizmetidir. TEKNONET, Kullanıcı ile İşletme arasındaki asıl hizmet bedelini tahsil etmez ve bu bedelin İşletmeye aktarımını gerçekleştirmez. Aksi açıkça belirtilmedikçe TEKNONET; Kullanıcı ile İşletme arasında kurulabilecek satış, eser, hizmet, vekalet veya benzeri sözleşmenin tarafı, işveren, yüklenici, alt yüklenici, satıcı, sağlayıcı, temsilci, kefil, garantör veya sigortacısı değildir.",
        "İşin kapsamı, fiyatı, kapora veya avans, ödeme zamanı ve yöntemi, fatura veya diğer mali belgeler, malzeme seçimi, teslim, iptal, gecikme, ayıp, garanti, iade, işçilik, zarar ve diğer tüm ticari şartlar Kullanıcı ile İşletme tarafından belirlenir. Platform dışında veya doğrudan taraflar arasında gerçekleştirilen ödeme ve para transferleri TEKNONET tarafından tahsil edilmiş veya güvence altına alınmış sayılmaz.",
        "Kullanıcı; bir İşletmeyle anlaşmadan, ödeme veya kapora yapmadan önce gerekli gördüğü kimlik, yetki, ruhsat, lisans, mesleki yeterlilik, vergi ve iletişim bilgilerini kontrol etmenin kendi sorumluluğunda olduğunu kabul eder. Platformda bir İşletmenin listelenmesi, eşleştirilmesi, doğrulanmış olarak gösterilmesi veya üst sıralarda yer alması, aksi açıkça belirtilmedikçe hizmetin kalitesi, güvenliği, fiyatı, sonucu veya İşletmenin tüm hukuki ve mesleki yeterlilikleri bakımından TEKNONET garantisi anlamına gelmez."
      ]},
      { title: "18. Uyuşmazlıklar, Fiziksel Olaylar ve Tarafların Sorumluluğu", paragraphs: [
        "Kullanıcı ile İşletme arasındaki görüşme, pazarlık, teklif, ödeme, işin yapılması veya yapılmaması, teslim, ayıp, gecikme, iptal, iade ve benzeri uyuşmazlıklar esas olarak ilgili taraflar arasındadır. Taraflar kendi fiil ve ihmallerinden ve kendi aralarındaki sözleşmesel yükümlülüklerinden sorumludur.",
        "Tarafların telefon, mesajlaşma, çevrim içi iletişim, keşif, iş yeri veya konut ziyareti, yüz yüze görüşme ya da hizmetin ifası sırasında gerçekleştirdiği tehdit, hakaret, taciz, fiziksel müdahale, kavga, hırsızlık, mala zarar verme, kişilik hakkı ihlali veya diğer hukuka aykırı fiiller ilgili fiili gerçekleştiren kişi veya kişilerin sorumluluğundadır. TEKNONET bu fiillerin tarafı veya faili değildir.",
        "Bu hükümler TEKNONET'in yürürlükteki emredici mevzuat uyarınca sözleşmeyle kaldırılamayan kendi kusur veya yükümlülüklerinden doğabilecek sorumluluğunu ortadan kaldırmaz."
      ]},
      { title: "19. Hukuka Uygun Kullanım, Yasaklı ve Kısıtlı Faaliyetler", paragraphs: [
        "Kullanıcı; Platformu Türkiye Cumhuriyeti mevzuatına, Türk Ceza Kanunu ve ilgili özel kanunlara, kamu düzenine ve genel ahlaka aykırı bir amaçla kullanmayacağını; suç teşkil eden bir mal, madde, ürün veya hizmeti istemeyeceğini, satın almaya veya temin etmeye yönelik talep oluşturmayacağını kabul, beyan ve taahhüt eder.",
        "Satışı, bulundurulması, temini, aracılığı, reklamı, tanıtımı veya halka arzı yasaklanmış ya da izne, ruhsata, lisansa, reçeteye, yetki belgesine veya başka bir resmi koşula bağlanmış ürün ve hizmetler, ancak yürürlükteki mevzuatın açıkça izin verdiği kapsam ve usulde konu edilebilir. Mevzuatın izin vermediği içerik Platformda yayımlanamaz.",
        "Uyuşturucu veya uyarıcı maddeler, yasa dışı silah veya mühimmat, kaçak veya sahte ürünler, yasa dışı bahis ve kumar, dolandırıcılık, sahtecilik, insan ticareti veya istismarı, müstehcen ve özellikle çocukların cinsel istismarına ilişkin içerikler ile suçtan kaynaklanan malvarlığı değerleri ve yürürlükteki mevzuata göre hukuka aykırı diğer mal, hizmet ve faaliyetler için Platform kullanılamaz.",
        "TEKNONET; hukuka aykırı, yasaklı, kısıtlı veya makul biçimde şüpheli gördüğü talep ve içerikleri otomatik veya manuel incelemeye alma, yayımlamama, kaldırma, hesabı geçici olarak kısıtlama ve gerekli hallerde mevzuat çerçevesinde yetkili mercilerle iş birliği yapma hakkını saklı tutar."
      ]},
      { title: "20. Beyan, Taahhüt ve İhlalin Sonuçları", paragraphs: [
        "Kullanıcı, üyelik oluşturmak ve Platformu kullanmakla bu Sözleşmedeki hukuka uygun kullanım kurallarına uyacağını; verdiği bilgi ve belgelerin doğru olacağını; üçüncü kişilerin haklarını ihlal etmeyeceğini kabul, beyan ve taahhüt eder.",
        "Kullanıcının kendi hukuka aykırı fiili, gerçeğe aykırı beyanı veya Sözleşme ihlali nedeniyle TEKNONET'in idari, adli veya üçüncü kişi talepleriyle karşılaşması halinde tarafların kusuru, illiyet bağı ve yürürlükteki mevzuat çerçevesindeki yasal sorumlulukları saklıdır."
      ]},
      { title: "21. Güncelleme, Hukuk ve İletişim", paragraphs: [
        "Koşullar mevzuat, Platform özellikleri veya ticari model değiştikçe güncellenebilir. Türkiye Cumhuriyeti hukuku uygulanır ve tüketicilerin kanunen yetkili mercilere başvuru hakları saklıdır."
      ]}
    ]
  },
  {
    slug: "isletme-kosullari",
    title: "İşletme ve Hizmet Sağlayıcı Koşulları",
    summary: "İşletme profili, teklif verme, hizmet sorumluluğu, değerlendirmeler ve ücretli hizmetler.",
    sections: [
      { title: "1. Kapsam ve Platformun Rolü", paragraphs: [
        "Neye İhtiyaç Var, Atilla Alıcı – TEKNONET BİLGİSAYAR YAZILIM tarafından işletilen dijital eşleştirme ve yönlendirme platformudur. İşletmeler, aksi belirtilmedikçe TEKNONET'in çalışanı, şubesi, acentesi veya temsilcisi değildir."
      ]},
      { title: "2. İşletme Başvurusu ve Bilgilerin Doğruluğu", paragraphs: [
        "İşletme, başvuru ve profil bilgilerinin doğru ve güncel olduğunu kabul eder. Faaliyet için ruhsat, izin, yetki belgesi, diploma, sertifika veya mesleki yeterlilik gerekiyorsa bunların temini ve geçerliliği İşletmenin sorumluluğundadır. Platform gerektiğinde ek bilgi veya belge isteyebilir."
      ]},
      { title: "3. İşletme Profili", paragraphs: [
        "Onaylanan işletmelerin adı, açıklaması, hizmetleri, hizmet bölgeleri, iletişim seçenekleri, görselleri ve değerlendirme bilgileri Platformda gösterilebilir. İşletme bu bilgileri güncel tutmakla sorumludur."
      ]},
      { title: "4. Kullanıcı İhtiyaçları ve Teklifler", paragraphs: [
        "Platform ihtiyaçları kategori, hizmet, konum ve diğer uygunluk kriterleri ile İşletmelerle eşleştirebilir. Teklifler açık, gerçeğe uygun ve yanıltıcı olmayan biçimde hazırlanmalı; zorunlu ek maliyetler gizlenmemelidir."
      ]},
      { title: "5. Kullanıcıyla İletişim ve Kişisel Veriler", paragraphs: [
        "Platform üzerinden elde edilen kullanıcı iletişim bilgileri yalnızca ilgili hizmet süreci ve hukuka uygun amaçlar için kullanılmalıdır. Kullanıcı verileri izinsiz reklam listesine eklenemez, satılamaz veya ilgisiz üçüncü kişilere aktarılamaz."
      ]},
      { title: "6. Hizmetin İfası ve Mali Yükümlülükler", paragraphs: [
        "Hizmetin kalitesi, güvenliği, kullanılan malzemeler, personel, garanti ve satış sonrası yükümlülükler ilgili İşletmeye aittir. İşletme kendi gelirlerinin vergilendirilmesi ve gerekli mali belgelerin düzenlenmesinden sorumludur."
      ]},
      { title: "7. Değerlendirmeler", paragraphs: [
        "Gerçek hizmet deneyimine dayalı kullanıcı değerlendirmeleri yalnızca olumsuz oldukları için kaldırılamaz. Sahte yorum, manipülasyon, hakaret, kişisel veri açıklama veya hukuka aykırı içerik incelemeye alınabilir."
      ]},
      { title: "8. Sıralama, Reklam ve Ücretli Hizmetler", paragraphs: [
        "Görünürlük; uygunluk, konum, profil bilgileri, kullanıcı değerlendirmeleri ve Platformun objektif kriterlerinden etkilenebilir. Platform işletmelere yıllık dijital üyelik ve dijital vitrin paketleri sunar; ayrıca sunulması halinde öne çıkarma, sponsorlu listeleme, reklam alanı, gelişmiş araç ve istatistik gibi ücretli özellikler ilgili kapsam ve koşullarla sağlanabilir.",
        "Ücretli olarak öne çıkarılan içerikler kullanıcı açısından yanıltıcı olmayacak biçimde belirtilir. İşletmenin açıkça satın almadığı ücretli bir hizmet için kendiliğinden ödeme yükümlülüğü oluşturulmaz."
      ]},
      { title: "9. Yasaklanan Davranışlar", paragraphs: [
        "Sahte profil, yanıltıcı belge, gerçekte sunulmayan hizmet, spam, tehdit, taciz, sahte teklif veya yorum, izinsiz veri toplama ve sistem güvenliğini ihlal etme yasaktır."
      ]},
      { title: "10. Askıya Alma ve Kapatma", paragraphs: [
        "Ciddi veya tekrarlanan kural ihlali, sahtecilik, güvenlik riski, hukuka aykırı faaliyet veya kullanıcıların zarar görme riski durumunda profil geçici olarak askıya alınabilir veya gerekli hallerde kapatılabilir."
      ]},
      { title: "11. Fikri Mülkiyet ve İçerikler", paragraphs: [
        "İşletme Platforma yüklediği logo, fotoğraf, marka ve diğer içerikleri kullanmaya yetkili olduğunu kabul eder. İçeriğin mülkiyeti sırf Platforma yüklenmesi nedeniyle TEKNONET'e geçmez."
      ]},
      { title: "12. İşletmenin Bağımsızlığı ve Hizmetten Doğan Sorumluluk", paragraphs: [
        "İşletme; Kullanıcıyla kuracağı hukuki ve ticari ilişkinin bağımsız tarafıdır. Aksi açıkça belirtilmedikçe TEKNONET; İşletmenin çalışanı, işvereni, ortağı, acentesi, temsilcisi, yüklenicisi, alt yüklenicisi, kefili, garantörü veya sigortacısı değildir ve Kullanıcıya sunulan mal veya hizmetin satıcısı ya da sağlayıcısı sıfatını taşımaz.",
        "İşletme; verdiği teklif, fiyat, kapora veya avans, tahsilat, fatura ve diğer mali belgeler, işin kapsamı, malzeme, personel, iş sağlığı ve güvenliği, mesleki yeterlilik, hizmet kalitesi, teslim, gecikme, ayıp, garanti, satış sonrası yükümlülükler, iptal ve iadeler dahil Kullanıcıya karşı üstlendiği yükümlülüklerden kendisinin sorumlu olduğunu kabul eder.",
        "Kullanıcı ile İşletme arasındaki ticari veya kişisel uyuşmazlıklar ile görüşme, keşif veya hizmet ifası sırasında meydana gelebilecek tehdit, hakaret, taciz, fiziksel müdahale, kavga, hırsızlık, mala zarar veya diğer hukuka aykırı fiiller ilgili tarafların ve fiili gerçekleştiren kişilerin sorumluluğundadır. Bu hüküm TEKNONET'in emredici mevzuat uyarınca sözleşmeyle kaldırılamayan kendi sorumluluklarını ortadan kaldırmaz."
      ]},
      { title: "13. Ruhsat, İzin, Mesleki Yeterlilik ve Mevzuata Uygunluk", paragraphs: [
        "İşletme; sunduğu faaliyet için kanunen gerekli her türlü ruhsat, lisans, izin, yetki belgesi, mesleki yeterlilik, oda veya sicil kaydı ve diğer resmi şartları sağlamak ve bunların geçerliliğini korumakla yükümlüdür. TEKNONET'in belge talep etmesi veya bazı belgeleri kontrol etmesi, İşletmenin yasal yükümlülüklerini devraldığı anlamına gelmez.",
        "İşletme; Türkiye Cumhuriyeti mevzuatına, Türk Ceza Kanunu ve ilgili özel kanunlara aykırı hiçbir mal veya hizmeti sunmayacağını; suç teşkil eden faaliyette bulunmayacağını; satışı, bulundurulması, temini, aracılığı, reklamı veya tanıtımı yasaklanmış ya da izne tabi ürün ve hizmetleri mevzuata aykırı biçimde Platformda yayımlamayacağını kabul, beyan ve taahhüt eder.",
        "İşletme; uyuşturucu veya uyarıcı madde, yasa dışı silah veya mühimmat, kaçak veya sahte ürün, yasa dışı bahis veya kumar, dolandırıcılık, sahtecilik, insan ticareti veya istismarı, müstehcen ve özellikle çocukların cinsel istismarına ilişkin içerikler, suçtan kaynaklanan malvarlığı değerleri ve yürürlükteki mevzuata göre hukuka aykırı diğer mal, hizmet veya faaliyetleri teklif etmeyeceğini, tanıtmayacağını, temin etmeyeceğini ve bunlara aracılık etmeyeceğini kabul, beyan ve taahhüt eder.",
        "Reklamı veya tanıtımı kanunla yasaklanan ya da özel kurallara bağlanan mal ve hizmetlerde İşletme ilgili sektörel reklam ve tanıtım mevzuatına uymakla yükümlüdür. Ücretli üyelik veya Platformda bulunma hakkı, hukuka aykırı içerik yayımlama hakkı vermez."
      ]},
      { title: "14. Moderasyon, İhlal Sistemi ve Askıya Alma", paragraphs: [
        "TEKNONET; Platformun güvenliği, mevzuata uyum ve kullanıcıların korunması amacıyla işletme profili, açıklama, teklif, görsel ve diğer içerikleri otomatik veya manuel yöntemlerle inceleyebilir. Şüpheli içerik yönetici incelemesine alınabilir; profil geçici olarak pasife alınabilir veya içerik yayından kaldırılabilir.",
        "Yasaklı veya kısıtlı içerik ve benzeri ciddi sözleşme ihlallerinde İşletmeye moderasyon ihlali kaydedilebilir. Platformun yürürlükteki moderasyon politikasında üç ihlal eşiğinin uygulanması halinde üçüncü ihlale ulaşan İşletmenin profili pasife alınabilir ve hesabı fesih incelemesine alınabilir. TEKNONET, açıkça suç teşkil eden veya Platform ya da üçüncü kişiler açısından ciddi ve yakın risk oluşturan hallerde üç ihlal eşiğini beklemeksizin içeriği kaldırma, hesabı askıya alma veya mevzuatın izin verdiği ölçüde sözleşmeyi haklı nedenle sona erdirme hakkını saklı tutar.",
        "Moderasyon kararı İşletmeye Platform içi bildirim, kayıtlı elektronik iletişim kanalı veya uygun başka bir yöntemle bildirilebilir. İşletme, hatalı olduğunu düşündüğü bir moderasyon kararının yeniden incelenmesini Platformun sunduğu itiraz veya destek kanalları üzerinden talep edebilir."
      ]},
      { title: "15. Haklı Fesih, Ücretli Üyelik ve İade Sonuçları", paragraphs: [
        "İşletmenin yasaklı veya kısıtlı faaliyet, hukuka aykırı içerik, sahte veya yanıltıcı bilgi, güvenlik ihlali ya da bu Sözleşmenin ciddi veya tekrarlanan ihlali nedeniyle hesabının haklı sebeple kapatılması veya sözleşmesinin sona erdirilmesi, İşletmenin kendi sözleşmeye aykırı davranışından kaynaklanan bir yaptırım niteliğindedir.",
        "İşletme, ücretli üyelik veya yıllık paket satın almış olmasının Platform kurallarını ihlal etme ya da profilinin her koşulda yayında tutulmasını isteme hakkı vermediğini kabul eder. Özellikle üç moderasyon ihlaline ulaşılması sonucunda yapılan inceleme ile ihlallerin doğrulanması ve sözleşmenin İşletmenin kusurlu veya sözleşmeye aykırı davranışı nedeniyle haklı sebeple sona erdirilmesi halinde, yürürlükteki emredici mevzuat hükümleri saklı kalmak kaydıyla, kullanılmayan üyelik dönemi veya kalan paket süresi için ücret iadesi, indirim, tazminat, cezai şart veya benzeri ad altında bir bedel talep edilemeyeceğini İşletme kabul, beyan ve taahhüt eder.",
        "Bu hüküm; TEKNONET'in kendi kusurundan, hiç sunulmayan ücretli Platform hizmetinden veya emredici mevzuat gereği iadesi zorunlu bir bedelden doğabilecek hakları ortadan kaldıracak şekilde yorumlanamaz. Herhangi bir iade veya mahsup yükümlülüğünün emredici mevzuattan doğması halinde ilgili mevzuat uygulanır."
      ]},
      { title: "16. İşletmenin Tazmin ve Rücu Sorumluluğu", paragraphs: [
        "İşletmenin hukuka aykırı faaliyeti, gerçeğe aykırı beyanı, gerekli ruhsat veya izinlere sahip olmaması, üçüncü kişilerin haklarını ihlal etmesi, Kullanıcıya karşı yükümlülüklerini ihlal etmesi veya bu Sözleşmeye aykırı davranması nedeniyle TEKNONET'e yöneltilen talep, idari yaptırım, mahkeme veya hakem kararı ya da üçüncü kişi zararı bakımından; İşletmenin kusuru ve fiili ile zarar arasındaki illiyet bağı ölçüsünde TEKNONET'in kanunen İşletmeye rücu edebileceği zarar, gider ve feriler saklıdır.",
        "Bu madde TEKNONET'in kendi kusurundan veya kanunen kendisine ait yükümlülüklerden doğan sorumluluğu İşletmeye aktarmak amacıyla yorumlanamaz."
      ]},
      { title: "17. Kayıtlar, Bildirimler ve Deliller", paragraphs: [
        "Platform üzerinde oluşturulan başvuru, profil, teklif, moderasyon, bildirim, işlem zamanı, güvenlik ve benzeri sistem kayıtları; kişisel verilerin korunması ve ilgili usul hukuku hükümleri saklı kalmak üzere, uyuşmazlıkların araştırılması, Platform güvenliği ve hukuki hakların korunması amacıyla saklanabilir ve kanunen izin verilen ölçüde delil olarak ileri sürülebilir.",
        "İşletme, hesap ve iletişim bilgilerini güncel tutmakla yükümlüdür. Platformda kayıtlı iletişim kanalına gönderilen bildirimlerin ulaştırılabilmesi için gerekli güncellemeleri yapmak İşletmenin sorumluluğundadır."
      ]},
      { title: "18. Güncelleme ve Uygulanacak Hukuk", paragraphs: [
        "Bu koşullar mevzuat, ticari model ve Platform özellikleri değiştikçe güncellenebilir. Türkiye Cumhuriyeti hukuku uygulanır; görevli ve yetkili merciler uyuşmazlığın niteliğine göre ilgili mevzuata göre belirlenir."
      ]}
    ]
  },
  {
    slug: "kvkk-aydinlatma",
    title: "KVKK Aydınlatma Metni",
    summary: "Kişisel verilerin hangi amaçlarla, hangi hukuki sebeplerle işlendiğine ilişkin aydınlatma.",
    sections: [
      { title: "1. Veri Sorumlusu", paragraphs: [
        "6698 sayılı Kişisel Verilerin Korunması Kanunu kapsamında veri sorumlusu Atilla Alıcı – TEKNONET BİLGİSAYAR YAZILIM'dır. Bu metin neyeihtiyacvar.com ziyaretçileri, kullanıcıları ve işletme hesapları için hazırlanmıştır."
      ]},
      { title: "2. İşlenebilecek Kişisel Veriler", paragraphs: [
        "Kullanımınıza göre ad-soyad, e-posta, telefon, hesap bilgileri, il-ilçe, ihtiyaç ve işlem bilgileri, işletme profil bilgileri, değerlendirmeler, destek/iletişim kayıtları ile güvenlik için gerekli teknik ve oturum kayıtları işlenebilir.",
        "Platformun açıkça talep etmediği sağlık, biyometrik veya benzeri özel nitelikli kişisel verilerin serbest metin alanlarına yazılmaması gerekir."
      ]},
      { title: "3. İşleme Amaçları", paragraphs: [
        "Veriler; üyelik ve hesap yönetimi, doğrulama, ihtiyaç oluşturma, eşleştirme, teklif ve iletişim süreçleri, işletme profillerinin yönetimi, değerlendirme sistemi, destek, güvenlik, kötüye kullanımın önlenmesi, hukuki yükümlülüklerin yerine getirilmesi ve hakların korunması amacıyla işlenebilir."
      ]},
      { title: "4. Toplanma Yöntemi", paragraphs: [
        "Veriler kayıt ve profil formları, ihtiyaç ve teklif ekranları, işletme başvuruları, değerlendirmeler, destek kanalları, oturum ve doğrulama işlemleri ile Platformun kullanımı sırasında oluşan teknik kayıtlar aracılığıyla elektronik ortamda toplanabilir."
      ]},
      { title: "5. Hukuki Sebepler", paragraphs: [
        "İşlemin niteliğine göre sözleşmenin kurulması veya ifası, veri sorumlusunun hukuki yükümlülüğü, bir hakkın tesisi/kullanılması/korunması ve temel haklara zarar vermemek kaydıyla meşru menfaat gibi KVKK'daki uygun işleme şartlarına dayanılır. Açık rıza gereken ayrı bir işlem varsa rıza ayrıca alınır."
      ]},
      { title: "6. Aktarım", paragraphs: [
        "Gerekli olduğu ölçüde ilgili Kullanıcı veya İşletmelere, barındırma, e-posta, güvenlik ve yedekleme gibi teknik hizmet sağlayıcılara, hukuki ve mali hizmet sağlayıcılara ve kanuni yükümlülük halinde yetkili kamu kurumlarına aktarım yapılabilir."
      ]},
      { title: "7. Yurt Dışı Aktarımı", paragraphs: [
        "Kullanılan teknik hizmet sağlayıcıların altyapısının yurt dışında bulunması veya kişisel verilerin yurt dışına aktarılmasının söz konusu olması halinde, yürürlükteki KVKK'nın yurt dışına veri aktarımına ilişkin hükümleri ve uygulanabilir diğer mevzuat hükümleri doğrultusunda hareket edilir."
      ]},
      { title: "8. Saklama ve Güvenlik", paragraphs: [
        "Veriler işleme amacının gerektirdiği ve mevzuatın öngördüğü süre boyunca saklanır; amaç ve hukuki gereklilik ortadan kalktığında silinir, yok edilir veya anonimleştirilir. Erişim yetkileri, kimlik doğrulama, güvenli bağlantı, loglama, güncelleme ve yedekleme gibi tedbirler uygulanabilir."
      ]},
      { title: "9. KVKK Kapsamındaki Haklar", paragraphs: [
        "KVKK'nın 11. maddesi kapsamında kişisel verilerinizin işlenip işlenmediğini öğrenme, bilgi talep etme, amacını öğrenme, aktarılan üçüncü kişileri bilme, yanlış verilerin düzeltilmesini isteme, şartları varsa silme/yok etme talep etme, otomatik analiz sonucuna itiraz etme ve kanuna aykırı işleme nedeniyle zararın giderilmesini isteme haklarına sahipsiniz."
      ]},
      { title: "10. Başvuru Yöntemi", paragraphs: [
        "KVKK kapsamındaki taleplerinizi veri sorumlusu Atilla Alıcı – TEKNONET BİLGİSAYAR YAZILIM'a; Ahmet Yesevi Mah. Çardak Cad. No: 33/1 Merkez / Osmaniye adresine yazılı olarak, atilla.alici@hs01.kep.tr KEP adresine veya mevzuatta öngörülen diğer başvuru yöntemleriyle iletebilirsiniz. Genel iletişim için destek@neyeihtiyacvar.com adresi kullanılabilir."
      ]},
      { title: "11. Aydınlatma ve Açık Rızanın Ayrılığı", paragraphs: [
        "Bu metin bilgilendirme amacı taşıyan bir aydınlatma metnidir. Genel bir kişisel veri işleme rızası yerine, açık rıza gerçekten gereken ayrı bir işlem varsa bu işlem özelinde ayrıca rıza alınır."
      ]}
    ]
  },
  {
    slug: "gizlilik",
    title: "Gizlilik Politikası",
    summary: "Platformdaki bilgi güvenliği, veri paylaşımı ve gizlilik yaklaşımımız.",
    sections: [
      { title: "1. Gizlilik Yaklaşımımız", paragraphs: [
        "İhtiyacımız olmayan kişisel veriyi toplamamak, topladığımız veriyi belirli amaçlarla kullanmak, erişimi gerektiği ölçüde sınırlandırmak ve kullanıcı verilerini ticari bir ürün olarak satmamak temel yaklaşımımızdır."
      ]},
      { title: "2. Kullanılabilecek Bilgiler", paragraphs: [
        "Ad-soyad, e-posta, telefon, hesap bilgileri, konum, ihtiyaçlar, hizmet tercihleri, teklifler, işletme bilgileri ve görselleri, değerlendirmeler, işlem kayıtları ve güvenlik için gerekli teknik bilgiler işlenebilir."
      ]},
      { title: "3. Bilgileri Neden Kullanıyoruz?", paragraphs: [
        "Üyelik, doğrulama, ihtiyaç oluşturma, eşleştirme, teklif, kullanıcı-işletme iletişimi, işletme profilleri, değerlendirme sistemi, destek, güvenlik ve kötüye kullanımın önlenmesi için kullanılabilir."
      ]},
      { title: "4. Kullanıcı ile İşletme Arasındaki Paylaşım", paragraphs: [
        "İhtiyaç türü, kategori, konum ve hizmet sürecinin yürütülmesi için gerekli bilgiler uygun işletmelere gösterilebilir. İletişim bilgileri Platformun ilgili özelliğinin çalışma şekline ve hukuki gerekliliklere göre paylaşılır."
      ]},
      { title: "5. Kişisel Verileri Satmıyoruz", paragraphs: [
        "Kullanıcıların kişisel verileri kişisel veri ticareti amacıyla üçüncü kişilere satılmaz. Teknik hizmet sağlayıcılarla veya yetkili mercilerle mevzuata uygun gerekli aktarımlar bu kapsamın dışındadır."
      ]},
      { title: "6. Hesap Güvenliği", paragraphs: [
        "Şifrelerin okunabilir düz metin olarak saklanması hedeflenen sistem mimarisinin parçası değildir. Güvenli kimlik doğrulama, e-posta doğrulama, oturum yönetimi ve gerekli teknik tedbirler kullanılabilir."
      ]},
      { title: "7. İşletme Profilleri ve Yorumlar", paragraphs: [
        "İşletme adı, açıklama, hizmetler, hizmet bölgesi, görseller ve değerlendirme bilgileri kamuya açık profilde gösterilebilir. Kullanıcılar yorumlarda gereksiz kişisel veri veya özel yazışma paylaşmamalıdır."
      ]},
      { title: "8. Teknik Kayıtlar ve Hizmet Sağlayıcıları", paragraphs: [
        "IP, oturum, işlem zamanı, hata ve güvenlik kayıtları Platform güvenliği için işlenebilir. Barındırma, e-posta, güvenlik, yedekleme ve benzeri teknik hizmetlerde üçüncü taraf sağlayıcılardan yararlanılabilir."
      ]},
      { title: "9. Saklama, Silme ve Hesap Kapatma", paragraphs: [
        "Veriler süresiz saklanmak üzere toplanmaz. Hizmet, hukuki yükümlülük, güvenlik ve hakların korunması için gereken süre sonunda ilgili mevzuata uygun biçimde silinir, yok edilir veya anonimleştirilir."
      ]},
      { title: "10. Pazarlama ve Çerezler", paragraphs: [
        "Hizmet bildirimleri ile pazarlama iletileri ayrılır. Pazarlama izni gerekiyorsa ayrıca alınır. Analitik veya reklam amaçlı zorunlu olmayan çerezler kullanılırsa Çerez Politikası ve gerekli tercih mekanizması uygulanır."
      ]},
      { title: "11. Güncelleme", paragraphs: [
        "Platform özellikleri, teknolojiler veya mevzuat değiştikçe bu politika güncellenebilir. Güncel sürüm neyeihtiyacvar.com üzerinde yayımlanır."
      ]}
    ]
  },
  {
    slug: "cerez-politikasi",
    title: "Çerez Politikası",
    summary: "Çerezler ve tarayıcı depolama teknolojilerinin kullanım esasları.",
    sections: [
      { title: "1. Çerez Nedir?", paragraphs: [
        "Çerezler bir internet sitesi ziyaret edildiğinde tarayıcı veya cihazda saklanabilen küçük veri dosyalarıdır. Benzer amaçlarla localStorage ve benzeri tarayıcı depolama teknolojileri de kullanılabilir."
      ]},
      { title: "2. Kullanım Amaçları", paragraphs: [
        "Oturumun güvenli biçimde sürdürülmesi, kimlik doğrulama, temel Platform fonksiyonlarının çalışması, güvenlik ve gerekli teknik tercihlerin hatırlanması amacıyla çerez veya benzeri teknolojiler kullanılabilir."
      ]},
      { title: "3. Zorunlu Çerezler ve Teknik Depolama", paragraphs: [
        "Platformun temel özellikleri için teknik olarak gerekli çerezler veya tarayıcı depolama kayıtları kullanılabilir. Bunların engellenmesi oturum, hesap güvenliği veya bazı temel özelliklerin çalışmamasına neden olabilir."
      ]},
      { title: "4. Analitik ve Reklam Çerezleri", paragraphs: [
        "Mevcut politika Google Analytics, Meta Pixel veya benzeri reklam/davranışsal takip teknolojilerinin kullanıldığını varsaymaz. İleride zorunlu olmayan analitik veya reklam teknolojileri kullanılırsa gerekli bilgilendirme yapılır ve mevzuat gerektiriyorsa kullanıcı tercihi alınır."
      ]},
      { title: "5. Birinci ve Üçüncü Taraf Teknolojiler", paragraphs: [
        "Birinci taraf teknolojiler doğrudan neyeihtiyacvar.com tarafından, üçüncü taraf teknolojiler ise Platformda kullanılan hizmet sağlayıcılar tarafından oluşturulabilir. Kullanılan teknolojiler değiştiğinde bu politika ve gerekli olduğu ölçüde ilgili çerez veya depolama bilgileri güncellenir."
      ]},
      { title: "6. Çerez Envanteri", paragraphs: [
        "Platformda kullanılan çerez ve benzeri tarayıcı depolama teknolojileri, kullanım amaçları ve gerekli olduğu ölçüde saklama süreleri bakımından takip edilir. Yeni bir teknoloji kullanılmaya başlanması veya mevcut kullanımın değişmesi halinde ilgili bilgilendirmeler güncellenir."
      ]},
      { title: "7. Tercihlerin Yönetilmesi", paragraphs: [
        "Kullanıcılar tarayıcı ayarlarından çerezleri görüntüleyebilir, silebilir veya engelleyebilir. Açık rıza gerektiren zorunlu olmayan çerezler kullanılmaya başlanırsa Platform üzerinden kabul, ret ve tercihleri değiştirme imkanı sağlanır."
      ]},
      { title: "8. Çerez Banner Yaklaşımı", paragraphs: [
        "Yalnızca teknik olarak gerekli ve açık rıza gerektirmeyen teknolojiler kullanılıyorsa sırf alışılmış olduğu için yanıltıcı bir tüm çerezleri kabul ekranı gösterilmez. Rıza gerektiren çerezler kullanılırsa uygun tercih paneli oluşturulur."
      ]},
      { title: "9. KVKK ve Yurt Dışı Aktarım", paragraphs: [
        "Çerezler aracılığıyla elde edilen bilgiler kişisel veri niteliğindeyse KVKK uygulanır. Üçüncü taraf teknoloji yurt dışına veri aktarımına neden oluyorsa ilgili aktarım ayrıca değerlendirilir."
      ]},
      { title: "10. Güncelleme", paragraphs: [
        "Teknik altyapı veya kullanılan teknolojiler değiştikçe Çerez Politikası ve çerez envanteri güncellenir."
      ]}
    ]
  },
  {
    slug: "ucretli-isletme-uyeligi",
    title: "Mesafeli Hizmet Satış ve İşletme Üyeliği Sözleşmesi",
    summary:
      "Neye İhtiyaç Var işletme üyeliğinin satın alınması, kullanımı, süresi ve tarafların hak ve yükümlülükleri.",
    sections: [
      {
        title: "Sürüm Bilgisi",
        paragraphs: [
          `Sözleşme sürümü: ${MEMBERSHIP_LEGAL_VERSION}`,
          `Yürürlük tarihi: ${MEMBERSHIP_LEGAL_EFFECTIVE_DATE}`
        ]
      },
      {
        title: "1. Taraflar",
        paragraphs: [
          "İşbu sözleşmenin hizmet sağlayıcısı Atilla Alıcı – TEKNONET BİLGİSAYAR YAZILIM'dır. İşletme adresi Ahmet Yesevi Mah. Çardak Cad. No: 33/1 Merkez / Osmaniye'dir. Elektronik posta adresi destek@neyeihtiyacvar.com, KEP adresi atilla.alici@hs01.kep.tr'dir. Esnaf Sicil No: 44745, Oda Sicil No: 1537'dir.",
          "Sözleşmenin diğer tarafı, neyeihtiyacvar.com üzerinden ücretli veya promosyonlu işletme üyeliği başlatan gerçek veya tüzel kişi işletme ya da hizmet sağlayıcıdır. Bu metinde kısaca İşletme olarak anılır."
        ]
      },
      {
        title: "2. Sözleşmenin Konusu",
        paragraphs: [
          "Bu sözleşmenin konusu, İşletmenin satın aldığı yıllık Neye İhtiyaç Var dijital üyelik ve dijital vitrin paketinin sunulmasına ilişkin tarafların hak ve yükümlülüklerinin belirlenmesidir.",
          "Satın alınan paket; İşletmenin Platformda dijital vitrin oluşturması, paket kapsamında tanımlanan hizmet veya kategori alanlarında görünürlük kazanması ve Platformun ilgili işletme özelliklerinden yararlanması için sunulan dijital platform hizmetidir."
        ]
      },
      {
        title: "3. Platformun Rolü ve Tahsil Edilen Bedelin Niteliği",
        paragraphs: [
          "Neye İhtiyaç Var, kullanıcıların ihtiyaçlarına uygun işletmeleri keşfetmesini ve işletmelerle iletişim kurmasını kolaylaştıran dijital bir platformdur.",
          "Neye İhtiyaç Var tarafından tahsil edilen üyelik bedeli yalnızca İşletmenin satın aldığı dijital üyelik, dijital vitrin ve ilgili platform hizmetlerinin bedelidir.",
          "Kullanıcı ile İşletme arasında gerçekleştirilecek asıl hizmetin bedeli Neye İhtiyaç Var tarafından bu üyelik sözleşmesi kapsamında tahsil edilmez. Kullanıcı ile İşletme arasındaki hizmet ilişkisinin fiyatı, kapsamı, ifası, faturası, garantisi ve diğer ticari koşulları ilgili tarafların sorumluluğundadır."
        ]
      },
      {
        title: "4. Paket, Kapsam ve Fiyat",
        paragraphs: [
          "İşletme, satın alma işlemini tamamlamadan önce KOBİ üyeliğinin adını, yıllık bedelini, paket kapsamında tanımlanan hizmet hakkını ve varsa uygulanmış promosyon veya indirimi ödeme veya kayıt tamamlama ekranında görür.",
          "Platformda KOBİ yıllık işletme üyeliği sunulur. İşletme için geçerli paket ve bedel, işlemin tamamlandığı anda satın alma ekranında gösterilen ve işlem kaydında yer alan paket ve bedeldir. Platformda İşletmeye gösterilen paket fiyatları KDV dahil nihai tutarlardır.",
          "Promosyon kodu veya kampanya uygulanması halinde indirim tutarı ve ödenecek nihai tutar işlem tamamlanmadan önce gösterilir."
        ]
      },
      {
        title: "5. Üyelik Süresi ve Aktivasyon",
        paragraphs: [
          "İşletme üyeliği, satın alma veya promosyon kapsamında aksi açıkça belirtilmedikçe yıllık olarak sunulur.",
          "Yeni işletme üyelikleri, ödemenin doğrulanması ve gerekli başvuru bilgi ve belgelerinin eksiksiz sunulmasından itibaren en geç 1 iş günü içerisinde aktive edilir veya başvurunun reddedilmesi halinde İşletmeye bilgi verilir. 0 TL üyeliklerde ödeme doğrulaması şartı aranmaz.",
          "Üyelik dönemi, ilgili paket üyeliğinin sistemde aktive edildiği tarihten itibaren başlar. İşletme başvurusunun mevzuat, güvenlik, doğrulama veya Platform kuralları kapsamında incelemeye tabi tutulması halinde dijital vitrinin herkese açık yayımlanması ayrıca onay sürecine bağlı olabilir.",
          "Ücretin ödenmiş veya promosyonla sıfırlanmış olması, gerçeğe aykırı bilgi içeren ya da Platform kurallarına veya mevzuata aykırı bir işletme profilinin yayımlanmasını zorunlu kılmaz."
        ]
      },
      {
        title: "6. Promosyonlu ve 0 TL Üyelikler",
        paragraphs: [
          "Bir promosyon veya kampanya sonucunda paket bedelinin tamamen indirilerek 0 TL olması halinde İşletme ödeme yapmadan üyelik başvurusunu tamamlayabilir.",
          "Bedelin 0 TL olması, paket kapsamında sunulan dijital hizmetin veya bu sözleşmenin uygulanmasını ortadan kaldırmaz. Parasal olarak tahsil edilmemiş bir tutar için nakdi iade hakkı doğmaz."
        ]
      },
      {
        title: "7. Üyelik Kapsamı ve Kullanım Hakları",
        paragraphs: [
          "KOBİ üyeliği kapsamında sunulan hizmet grubu, alt hizmet ve diğer dijital vitrin hakları üyelik işlemi öncesinde İşletmeye bildirilir.",
          "Üyelik kapsamı ve fiyatı, yeni üyelik ve yenileme işlemleri için Platform tarafından belirlenebilir.",
          "Mevcut üyelik dönemine ilişkin sözleşmesel haklar ve emredici mevzuattan doğan haklar saklıdır."
        ]
      },
      {
        title: "8. İşletmenin Yükümlülükleri",
        paragraphs: [
          "İşletme; kayıt, fatura, iletişim, yetki, ruhsat, belge, hizmet ve profil bilgilerinin doğru, güncel ve hukuka uygun olmasından sorumludur.",
          "İşletme, yalnızca sunmaya yetkili olduğu hizmetleri yayımlamalı ve faaliyeti için mevzuat gereği zorunlu izin, ruhsat veya yetki belgelerini geçerli şekilde bulundurmalıdır.",
          "Yanıltıcı bilgi, sahte belge, üçüncü kişilerin haklarını ihlal eden içerik, hukuka aykırı hizmet veya Platformun güvenliğini tehlikeye düşüren kullanım yasaktır."
        ]
      },
      {
        title: "9. Faturalandırma ve Ödeme",
        paragraphs: [
          "İşletme, sisteme kaydettiği fatura bilgilerinin doğru ve güncel olmasından sorumludur.",
          "Ücretli üyelik ve üyelik yenileme ödemeleri, ödeme ekranında kullanıma sunulan yöntemlerle gerçekleştirilir. Havale/EFT ile ödeme yapılabilir. Kredi kartı ve banka kartı ile ödeme yöntemleri, ilgili ödeme altyapısı etkinleştirildiğinde kullanılabilir.",
          "Kartlı ödemeler, yetkili banka veya ödeme hizmeti sağlayıcısı aracılığıyla ve 3D Secure doğrulaması kullanılarak gerçekleştirilir. Kullanılan ödeme hizmeti sağlayıcısına ilişkin bilgiler ödeme sırasında İşletmeye sunulur.",
          "Kartlı ödeme işleminin başarılı sayılması için ödeme hizmeti sağlayıcısından alınan işlem sonucunun Platform tarafından doğrulanması gerekir.",
          "Havale/EFT yöntemini kullanan İşletme, banka transferinin açıklama kısmına kayıt sırasında bildirdiği işletme adını yazmalıdır.",
          "Havale/EFT ödemeleri, Platform Yönetimi tarafından banka hesap hareketleri üzerinden doğrulanır. Ödeme bildirimi tek başına ödeme onayı anlamına gelmez.",
          "Yeni ücretli üyeliklerde ödeme doğrulaması ve işletme onayı sonrasında faturalandırma süreci başlatılır. Üyelik yenilemelerinde tahsil edilen bedel için fatura düzenlenir. Yasal fatura düzenleme süreleri saklıdır."
        ]
      },
      {
        title: "10. Cayma, İptal, Fesih ve İade",
        paragraphs: [
          "Üyelik esas olarak ticari veya mesleki amaçla satın alınır. Bu amaçla hareket eden alıcılara tüketici mevzuatındaki 14 günlük cayma hakkı kendiliğinden uygulanmaz.",
          "İşlemin tüketici işlemi niteliğinde olması halinde tüketici, kanuni istisnalar saklı kalmak üzere sözleşmenin kurulduğu tarihten itibaren 14 gün içinde herhangi bir gerekçe göstermeden ve cezai şart ödemeden cayabilir.",
          "Cayma hakkı konusunda usulüne uygun bilgilendirme yapılmazsa cayma süresi, normal cayma süresinin bitiminden itibaren bir yıl sonra sona erer. Bu süre içinde gerekli bilgilendirme yapılırsa 14 günlük cayma süresi bilgilendirme tarihinden itibaren başlar.",
          "Cayma süresi sona ermeden tüketicinin onayı ile ifasına başlanan hizmetlere ilişkin kanuni istisna, ancak mevzuatta öngörülen şartların sağlanması halinde uygulanır. Üyeliğin aktive edilmesi tek başına cayma hakkının kaybedildiği anlamına gelmez.",
          "Geçerli cayma bildiriminin hizmet sağlayıcıya ulaşmasından itibaren en geç 14 gün içinde tahsil edilen bedel, tüketicinin satın alırken kullandığı ödeme aracına uygun şekilde, masrafsız ve tek seferde iade edilir.",
          "Cayma, iptal ve iade talepleri destek@neyeihtiyacvar.com adresine, atilla.alici@hs01.kep.tr KEP adresine veya Platformda ilan edilen diğer destek kanallarına iletilebilir.",
          "İade değerlendirmesinde üyeliğin aktive edilip edilmediği, hizmetin sunulmaya başlanıp başlanmadığı, talebin nedeni, kullanılan üyelik dönemi, varsa kampanya veya promosyon koşulları ve emredici mevzuat hükümleri dikkate alınır.",
          "Neye İhtiyaç Var'ın kendi kusuru nedeniyle satın alınan dijital üyelik hizmetinin hiç sunulamaması halinde tahsil edilen bedelin tamamı, kısmen sunulamaması halinde ise sunulamayan hizmet oranındaki bedel iade edilir.",
          "İşletmenin doğrulanmış ciddi veya tekrarlanan mevzuat, güvenlik ya da sözleşme ihlali nedeniyle üyeliğinin haklı sebeple sona erdirilmesi halinde, emredici mevzuattan ve Platformun kendi kusurundan doğan haklar saklı kalmak üzere kullanılmayan üyelik dönemi için ücret iadesi yapılmaz.",
          "Bu madde, emredici mevzuattan doğan ve sözleşmeyle sınırlandırılması mümkün olmayan hakları ortadan kaldırmaz. Ayrıntılı esaslar Cayma, İptal ve İade Politikası'nda açıklanır."
        ]
      },
      {
        title: "11. Otomatik Yenileme",
        paragraphs: [
          "Yıllık işletme üyeliği, aktivasyon tarihinden itibaren 12 ay geçerlidir. İlk üyelik bedeli tek seferde tahsil edilir.",
          "Üyelik süresi sonunda otomatik yenileme yapılmaz ve kayıtlı ödeme yönteminden otomatik tahsilat gerçekleştirilmez.",
          "İşletme, üyeliğini yenileme işlemi sırasında bildirilen kapsam ve fiyat üzerinden yenileyebilir."
        ]
      },
      {
        title: "12. Hizmetin Askıya Alınması veya Sonlandırılması",
        paragraphs: [
          "Mevzuata aykırılık, sahte veya yanıltıcı bilgi, güvenlik riski, üçüncü kişi haklarının ihlali, zorunlu yetki veya belgelerin bulunmaması ya da sözleşmenin ciddi veya tekrarlanan ihlali halinde işletme profili veya üyelik gerekli ölçüde askıya alınabilir veya sonlandırılabilir.",
          "Teknik bakım, güvenlik çalışması, mücbir sebep veya Platformun kontrolü dışındaki altyapı sorunları nedeniyle geçici hizmet kesintileri yaşanabilir. Makul olarak mümkün olan durumlarda hizmetin yeniden sağlanması için gerekli çalışmalar yürütülür."
        ]
      },
      {
        title: "13. Sözleşmenin Kurulması ve Kayıt",
        paragraphs: [
          "İşletmenin bu sözleşmeye erişebilmesi ve satın alma veya promosyonlu üyelik işlemini tamamlamadan önce sözleşmeyi kabul etmesi sağlanır.",
          "Elektronik ortamda gerçekleştirilen üyelik işlemine ilişkin paket, işlem zamanı, nihai tutar, promosyon bilgisi ve sözleşme kabulü gibi işlem kayıtları yürürlükteki mevzuat ve meşru ispat/güvenlik ihtiyaçları çerçevesinde saklanabilir."
        ]
      },
      {
        title: "14. Uyuşmazlık ve Uygulanacak Hukuk",
        paragraphs: [
          "Bu sözleşmeye Türkiye Cumhuriyeti hukuku uygulanır.",
          "Tarafların uyuşmazlık halinde kanunen yetkili mercilere başvuru hakları saklıdır. İşletmenin somut işlem bakımından tüketici sayıldığı istisnai durumlarda tüketici mevzuatından doğan emredici görev ve yetki kuralları ayrıca uygulanır."
        ]
      },
      {
        title: "15. İletişim",
        paragraphs: [
          "Hizmet sağlayıcı: Atilla Alıcı – TEKNONET BİLGİSAYAR YAZILIM",
          "Adres: Ahmet Yesevi Mah. Çardak Cad. No: 33/1 Merkez / Osmaniye",
          "Telefon: 0532 566 58 99",
          "E-posta: destek@neyeihtiyacvar.com",
          "KEP: atilla.alici@hs01.kep.tr",
          "Esnaf Sicil No: 44745 — Oda Sicil No: 1537"
        ]
      }
    ]
  },
  {
    slug: "iptal-iade-politikasi",
    title: "Cayma, İptal ve İade Politikası",
    summary:
      "Yıllık işletme üyeliklerinde iptal, fesih ve ücret iadesi taleplerinin değerlendirilmesine ilişkin esaslar.",
    sections: [
      {
        title: "Sürüm Bilgisi",
        paragraphs: [
          `Politika sürümü: ${MEMBERSHIP_LEGAL_VERSION}`,
          `Yürürlük tarihi: ${MEMBERSHIP_LEGAL_EFFECTIVE_DATE}`
        ]
      },
      {
        title: "1. Kapsam",
        paragraphs: [
          "Bu politika, Neye İhtiyaç Var tarafından işletmelere sunulan ücretli veya promosyonlu yıllık dijital üyelik, dijital vitrin ve ilgili platform hizmetlerine ilişkin iptal ve iade süreçlerini açıklar.",
          "Kullanıcı ile Platformdaki bir işletme arasında gerçekleştirilen asıl hizmete ilişkin ücret, kapora, iptal veya iade işlemleri bu politikanın kapsamında değildir; bunlar ilgili kullanıcı ile işletme arasındaki hukuki ve ticari ilişkiye tabidir."
        ]
      },
      {
        title: "2. Cayma, İptal veya İade Talebi Nasıl Yapılır?",
        paragraphs: [
          "Üyelik esas olarak ticari veya mesleki amaçla satın alınır. Bu amaçla hareket eden alıcılara tüketici mevzuatındaki 14 günlük cayma hakkı kendiliğinden uygulanmaz.",
          "İşlemin tüketici işlemi niteliğinde olması halinde tüketici, kanuni istisnalar saklı kalmak üzere sözleşmenin kurulduğu tarihten itibaren 14 gün içinde herhangi bir gerekçe göstermeden ve cezai şart ödemeden cayabilir.",
          "Cayma hakkı konusunda usulüne uygun bilgilendirme yapılmazsa cayma süresi, normal cayma süresinin bitiminden itibaren bir yıl sonra sona erer. Bu süre içinde gerekli bilgilendirme yapılırsa 14 günlük cayma süresi bilgilendirme tarihinden itibaren başlar.",
          "Cayma süresi sona ermeden tüketicinin onayı ile ifasına başlanan hizmetlere ilişkin kanuni istisna, ancak mevzuatta öngörülen şartların sağlanması halinde uygulanır. Üyeliğin aktive edilmesi tek başına cayma hakkının kaybedildiği anlamına gelmez.",
          "Geçerli cayma bildiriminin hizmet sağlayıcıya ulaşmasından itibaren en geç 14 gün içinde tahsil edilen bedel, tüketicinin satın alırken kullandığı ödeme aracına uygun şekilde, masrafsız ve tek seferde iade edilir.",
          "Cayma bildirimi destek@neyeihtiyacvar.com adresine, atilla.alici@hs01.kep.tr KEP adresine veya hizmet sağlayıcının belirtilen posta adresine yazılı olarak iletilebilir.",
          "Tüketici, örnek cayma formunu kullanabileceği gibi cayma kararını açıkça bildiren başka bir yazılı beyan da kullanabilir.",
          "Talebin hızlı değerlendirilebilmesi için ilgili üyelik ve hesap bilgileri belirtilebilir. Kanuni cayma hakkının kullanılması için gerekçe gösterilmesi zorunlu değildir."
        ]
      },
      {
        title: "Örnek Cayma Bildirim Formu",
        paragraphs: [
          "Muhatap: Atilla Alıcı – TEKNONET BİLGİSAYAR YAZILIM",
          "Adres: Ahmet Yesevi Mah. Çardak Cad. No: 33/1 Merkez / Osmaniye",
          "E-posta: destek@neyeihtiyacvar.com",
          "Bu form ile aşağıda belirtilen hizmetin sunulmasına ilişkin sözleşmeden cayma hakkımı kullandığımı bildiririm.",
          "Hizmetin adı: Neye İhtiyaç Var İşletme Üyeliği",
          "Sipariş veya sözleşme tarihi: ................................",
          "Tüketicinin adı ve soyadı: ................................",
          "Tüketicinin adresi: ................................",
          "Bildirim tarihi: ................................",
          "İmza (yalnızca kağıt ortamında gönderilmesi halinde): ................................"
        ]
      },
      {
        title: "3. Değerlendirme Esasları",
        paragraphs: [
          "Her iptal veya iade talebi; üyeliğin aktivasyon durumu, hizmetin sunulmaya başlanıp başlanmadığı, kullanılan süre, talebin nedeni, varsa promosyon veya kampanya, tarafların kusuru ve uygulanması zorunlu mevzuat hükümleri dikkate alınarak değerlendirilir.",
          "Ödemesi doğrulanmış ancak henüz aktive edilmemiş üyeliklerin iptalinde veya işletme başvurusunun reddedilmesi halinde tahsil edilen üyelik bedelinin tamamı iade edilir.",
          "İade talepleri en geç 7 iş günü içerisinde sonuçlandırılır. Onaylanan iadeler en geç 14 takvim günü içerisinde başlatılır. Mevzuatın öngördüğü daha kısa süreler ve zorunlu iade yükümlülükleri saklıdır.",
          "Bu politika, kanunen vazgeçilmesi mümkün olmayan bir hakkı kaldıracak veya sınırlandıracak şekilde uygulanmaz."
        ]
      },
      {
        title: "4. Neye İhtiyaç Var Kaynaklı Hizmet Sunulamaması",
        paragraphs: [
          "Satın alınan dijital üyelik hizmetinin Neye İhtiyaç Var'ın kendi kusuru nedeniyle hiç sunulamaması halinde tahsil edilen bedelin tamamı iade edilir.",
          "Hizmetin yalnızca bir bölümünün sunulabildiği durumlarda sunulamayan hizmet veya süre oranında iade yapılır."
        ]
      },
      {
        title: "5. İşletmenin Talebiyle Erken Sonlandırma",
        paragraphs: [
          "İşletme üyeliğinin sona erdirilmesini talep edebilir. Aktive edilmiş üyeliğin İşletmenin kendi isteğiyle erken sonlandırılması halinde, emredici mevzuattan doğan haklar ve Platformun sözleşmeye aykırılığından doğan haklar saklı kalmak üzere otomatik ücret iadesi yapılmaz.",
          "Varsa iade tutarı; hizmetin aktivasyonu, kullanılan dönem, sağlanan dijital hizmetler, kampanya veya promosyon koşulları ve uygulanması zorunlu mevzuat dikkate alınarak değerlendirilir."
        ]
      },
      {
        title: "6. Sözleşme veya Mevzuat İhlali",
        paragraphs: [
          "Sahte veya yanıltıcı bilgi, hukuka aykırı faaliyet, zorunlu yetki veya belge eksikliği, üçüncü kişi haklarının ihlali, güvenlik ihlali veya sözleşmenin ciddi ya da tekrarlanan ihlalinin doğrulanması sonucunda üyeliğin haklı sebeple sona erdirilmesi halinde, emredici mevzuattan ve Platformun kendi kusurundan doğan haklar saklı kalmak üzere kullanılmayan üyelik dönemi için ücret iadesi yapılmaz.",
          "Bu hüküm, emredici mevzuattan doğan hak ve sorumlulukları ortadan kaldırmaz."
        ]
      },
      {
        title: "7. Promosyon ve 0 TL Üyelikler",
        paragraphs: [
          "Promosyon sonucunda ödenecek tutarın 0 TL olduğu üyeliklerde İşletmeden tahsil edilmiş bir üyelik bedeli bulunmadığından nakdi ücret iadesi yapılmaz.",
          "Kısmi indirim uygulanmış ücretli işlemlerde varsa iade değerlendirmesi, İşletmenin fiilen ödediği nihai tutar ve ilgili kampanya koşulları esas alınarak yapılır."
        ]
      },
      {
        title: "8. İadenin Yapılma Yöntemi",
        paragraphs: [
          "Kredi kartı veya banka kartı ile yapılan ödemelerin iadeleri, ödeme yapılan karta ilgili banka veya ödeme hizmeti sağlayıcısı aracılığıyla gerçekleştirilir.",
          "Havale/EFT ödemelerinin iadeleri, ödemeyi yapan kişiye ait doğrulanmış banka hesabına gerçekleştirilir.",
          "İade işleminin banka tarafından hesaba veya karta yansıtılma süresi bankanın işlem süreçlerine bağlıdır. Mevzuattan doğan zorunlu iade süreleri saklıdır.",
          "İade işleminin durumu hakkında İşletmeye kayıtlı iletişim kanalları üzerinden bilgi verilebilir."
        ]
      },
      {
        title: "9. Ödeme Hataları ve Mükerrer Tahsilat",
        paragraphs: [
          "Teknik hata veya ödeme sürecindeki bir sorun nedeniyle aynı üyelik işlemi için mükerrer tahsilat yapıldığının doğrulanması halinde fazla tahsil edilen tutar, teknik ve hukuki olarak mümkün olduğu ölçüde ödeme yapılan kanala iade edilir.",
          "İşletmenin hesabından tutar düşmesine rağmen üyelik işleminin tamamlanmaması veya ödeme durumunun hatalı görünmesi halinde işlem kayıtları banka hesap hareketleriyle birlikte incelenir ve doğrulanan sonuca göre gerekli düzeltme veya iade işlemi gerçekleştirilir."
        ]
      },
      {
        title: "10. Ödeme İtirazları",
        paragraphs: [
          "İşletmenin ödeme, üyelik veya iade konusunda bir sorun yaşaması halinde öncelikle destek kanallarımız üzerinden bize ulaşması, işlemin hızlı biçimde araştırılmasına yardımcı olur.",
          "Bu hüküm İşletmenin bankasına, ödeme kuruluşuna, mahkemeye veya kanunen başvurabileceği diğer mercilere müracaat hakkını ortadan kaldırmaz."
        ]
      },
      {
        title: "11. İletişim",
        paragraphs: [
          "Atilla Alıcı – TEKNONET BİLGİSAYAR YAZILIM",
          "Adres: Ahmet Yesevi Mah. Çardak Cad. No: 33/1 Merkez / Osmaniye",
          "Telefon: 0532 566 58 99",
          "E-posta: destek@neyeihtiyacvar.com",
          "KEP: atilla.alici@hs01.kep.tr",
          "Esnaf Sicil No: 44745 — Oda Sicil No: 1537"
        ]
      }
    ]
  }
  ,
  {
    slug: "teslimat-iade-sartlari",
    title: "Teslimat ve İade Şartları",
    summary: "Dijital işletme üyeliğinin teslimi, aktivasyonu ve ücret iadesi şartları.",
    sections: [
      {
        title: "Belge Bilgileri",
        paragraphs: [
          `Belge sürümü: ${MEMBERSHIP_LEGAL_VERSION}`,
          `Yürürlük tarihi: ${MEMBERSHIP_LEGAL_EFFECTIVE_DATE}`
        ]
      },
      {
        title: "1. Hizmetin Niteliği",
        paragraphs: [
          "Neye İhtiyaç Var tarafından satılan KOBİ işletme üyeliği, elektronik ortamda sunulan yıllık dijital platform ve dijital vitrin hizmetidir.",
          "Fiziksel ürün gönderimi, kargo veya nakliye işlemi bulunmaz. Teslimat ücreti alınmaz."
        ]
      },
      {
        title: "2. Hizmetin Teslimi ve Aktivasyonu",
        paragraphs: [
          "Yeni işletme üyelikleri, ödeme doğrulaması ve gerekli işletme inceleme süreçlerinin tamamlanmasının ardından aktive edilir.",
          "Yeni işletme üyelikleri, ödemenin doğrulanması ve gerekli başvuru bilgi ve belgelerinin eksiksiz sunulmasından itibaren en geç 1 iş günü içerisinde aktive edilir veya başvurunun reddedilmesi halinde İşletmeye bilgi verilir. 0 TL üyeliklerde ödeme doğrulaması şartı aranmaz.",
          "Promosyon sonucunda 0 TL olan üyeliklerde ödeme şartı aranmaz.",
          "Üyelik başlangıç ve bitiş tarihleri işletme hesabında gösterilir. Yenileme işlemlerinde yeni üyelik dönemi mevcut üyelik şartlarına göre belirlenir."
        ]
      },
      {
        title: "3. Teslimat Sorunları",
        paragraphs: [
          "Ödeme yapılmasına rağmen üyelik hizmetinin sunulmaması halinde İşletme destek kanallarına başvurabilir.",
          "Platform kaynaklı olarak hiç sunulamayan hizmet için tam, kısmen sunulamayan hizmet için ilgili hizmet oranında iade yapılır."
        ]
      },
      {
        title: "4. İptal ve İade",
        paragraphs: [
          "Henüz aktive edilmemiş ücretli üyeliğin iptal edilmesi veya işletme başvurusunun reddedilmesi halinde tahsil edilen üyelik bedelinin tamamı iade edilir.",
          "Aktive edilmiş üyeliklerde cayma, iptal ve iade işlemleri Cayma, İptal ve İade Politikası hükümlerine göre değerlendirilir.",
          "Kanuni cayma hakkının geçerli olarak kullanılması halinde tahsil edilen bedel, bildirimin ulaşmasından itibaren en geç 14 gün içinde masrafsız ve tek seferde iade edilir.",
          "İade talepleri en geç 7 iş günü içerisinde sonuçlandırılır. Onaylanan iadeler en geç 14 takvim günü içerisinde başlatılır. Mevzuatın öngördüğü daha kısa süreler saklıdır."
        ]
      },
      {
        title: "5. İade Yöntemi",
        paragraphs: [
          "Kartlı ödemeler ödeme yapılan karta, Havale/EFT ödemeleri ödemeyi yapan kişiye ait doğrulanmış banka hesabına iade edilir.",
          "Promosyonla 0 TL olan üyeliklerde parasal iade yapılmaz."
        ]
      },
      {
        title: "6. İletişim",
        paragraphs: [
          "Hizmet sağlayıcı: Atilla Alıcı – TEKNONET BİLGİSAYAR YAZILIM",
          "E-posta: destek@neyeihtiyacvar.com",
          "KEP: atilla.alici@hs01.kep.tr"
        ]
      }
    ]
  },
  {
    slug: "on-bilgilendirme-formu",
    title: "Ön Bilgilendirme Formu",
    summary: "İşletme üyeliği satın alınmadan önce hizmet, fiyat, ödeme ve iade koşullarına ilişkin bilgilendirme.",
    sections: [
      {
        title: "Belge Bilgileri",
        paragraphs: [
          `Belge sürümü: ${MEMBERSHIP_LEGAL_VERSION}`,
          `Yürürlük tarihi: ${MEMBERSHIP_LEGAL_EFFECTIVE_DATE}`
        ]
      },
      {
        title: "1. Hizmet Sağlayıcı",
        paragraphs: [
          "Atilla Alıcı – TEKNONET BİLGİSAYAR YAZILIM",
          "Adres: Ahmet Yesevi Mah. Çardak Cad. No: 33/1 Merkez / Osmaniye",
          "Telefon: 0532 566 58 99",
          "E-posta: destek@neyeihtiyacvar.com",
          "KEP: atilla.alici@hs01.kep.tr",
          "Esnaf Sicil No: 44745 — Oda Sicil No: 1537"
        ]
      },
      {
        title: "2. Satın Alınan Hizmet",
        paragraphs: [
          "KOBİ yıllık işletme üyeliği ve dijital vitrin hizmeti sunulur.",
          "Satın alınacak üyeliğin kapsamı, hizmet hakları ve kullanım sınırları ödeme ekranında gösterilir."
        ]
      },
      {
        title: "3. Fiyat ve Ödeme",
        paragraphs: [
          "Üyeliğin yıllık liste fiyatı, varsa kampanya ve promosyon indirimleri ile KDV dahil ödenecek nihai tutar satın alma işlemi öncesinde gösterilir.",
          "Ödemeler ödeme ekranında etkin olan yöntemlerle gerçekleştirilir.",
          "Kartlı ödeme altyapısı etkinleştirildiğinde kredi kartı ve banka kartı ile güvenli ödeme yapılabilir."
        ]
      },
      {
        title: "4. Hizmet Süresi ve Teslimat",
        paragraphs: [
          "Üyelik 12 aylık dijital hizmettir. Fiziksel teslimat veya kargo ücreti bulunmaz.",
          "Aktivasyon ve işletme vitrininin yayımlanması ilgili ödeme doğrulaması ve işletme inceleme süreçlerine tabidir.",
          "Yeni işletme üyelikleri, ödemenin doğrulanması ve gerekli başvuru bilgi ve belgelerinin eksiksiz sunulmasından itibaren en geç 1 iş günü içerisinde aktive edilir veya başvurunun reddedilmesi halinde İşletmeye bilgi verilir. 0 TL üyeliklerde ödeme doğrulaması şartı aranmaz.",
          "Üyelik kendiliğinden yenilenmez ve otomatik tahsilat yapılmaz."
        ]
      },
      {
        title: "5. Cayma, İptal ve İade",
        paragraphs: [
          "Üyelik esas olarak ticari veya mesleki amaçla satın alınan işletme hizmetidir.",
          "Üyelik esas olarak ticari veya mesleki amaçla satın alınır. Bu amaçla hareket eden alıcılara tüketici mevzuatındaki 14 günlük cayma hakkı kendiliğinden uygulanmaz.",
          "İşlemin tüketici işlemi niteliğinde olması halinde tüketici, kanuni istisnalar saklı kalmak üzere sözleşmenin kurulduğu tarihten itibaren 14 gün içinde herhangi bir gerekçe göstermeden ve cezai şart ödemeden cayabilir.",
          "Cayma hakkı konusunda usulüne uygun bilgilendirme yapılmazsa cayma süresi, normal cayma süresinin bitiminden itibaren bir yıl sonra sona erer. Bu süre içinde gerekli bilgilendirme yapılırsa 14 günlük cayma süresi bilgilendirme tarihinden itibaren başlar.",
          "Cayma süresi sona ermeden tüketicinin onayı ile ifasına başlanan hizmetlere ilişkin kanuni istisna, ancak mevzuatta öngörülen şartların sağlanması halinde uygulanır. Üyeliğin aktive edilmesi tek başına cayma hakkının kaybedildiği anlamına gelmez.",
          "Geçerli cayma bildiriminin hizmet sağlayıcıya ulaşmasından itibaren en geç 14 gün içinde tahsil edilen bedel, tüketicinin satın alırken kullandığı ödeme aracına uygun şekilde, masrafsız ve tek seferde iade edilir.",
          "Cayma bildirimi destek@neyeihtiyacvar.com adresine, atilla.alici@hs01.kep.tr KEP adresine veya belirtilen posta adresine yazılı olarak iletilebilir. Örnek cayma formu politika belgesinde yer alır.",
          "Ayrıntılı koşullar Cayma, İptal ve İade Politikası ile Teslimat ve İade Şartları belgelerinde açıklanır."
        ]
      },
      {
        title: "6. Uyuşmazlıklar",
        paragraphs: [
          "Tarafların uyuşmazlığın niteliğine göre kanunen görevli ve yetkili mercilere başvuru hakları saklıdır."
        ]
      }
    ]
  }
];

export function getLegalDocument(slug: string) {
  return legalDocuments.find((document) => document.slug === slug);
}