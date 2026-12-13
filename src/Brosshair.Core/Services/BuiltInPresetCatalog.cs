using Brosshair.Core.Models;

namespace Brosshair.Core.Services;

/// <summary>
/// A hand-curated library of built-in crosshairs. Each preset intentionally differs in
/// geometry, color, thickness, outlines or rotation — there are no renamed duplicates.
/// </summary>
public static class BuiltInPresetCatalog
{
    private static readonly Lazy<IReadOnlyList<Preset>> LazyPresets = new(CreatePresets);

    public static IReadOnlyList<Preset> Presets => LazyPresets.Value;

    public static IReadOnlyList<string> Categories =>
    [
        PresetCategories.Classic,
        PresetCategories.Dot,
        PresetCategories.Circle,
        PresetCategories.TShape,
        PresetCategories.Square,
        PresetCategories.Minimal,
        PresetCategories.Bold,
        PresetCategories.Tactical,
        PresetCategories.Colorful
    ];

    private static IReadOnlyList<Preset> CreatePresets()
    {
        var list = new List<Preset>
        {
            // Classic crosshairs
            P("Klasik Beyaz", PresetCategories.Classic, "Her şeyi başlatan, dengeli dört kollu nişangah.",
                Style(10, 2, 6, "#FFFFFF")),
            P("Klasik Yeşil", PresetCategories.Classic, "Karanlık sahneler için yüksek görünürlüklü yeşil kollar.",
                Style(10, 2, 6, "#3DFF8B")),
            P("Klasik Camgöbeği", PresetCategories.Classic, "Keskin kenarlı, serin camgöbeği nişangah.",
                Style(10, 2, 6, "#4DE8FF")),
            P("Klasik Amber", PresetCategories.Classic, "Tozlu haritalarda iyi okunan sıcak amber kollar.",
                Style(10, 2, 6, "#FFC24D")),
            P("Klasik Kompakt", PresetCategories.Classic, "Yoğun arayüzler için daha küçük bir alan.",
                Style(6, 1.5, 4, "#FFFFFF")),
            P("Klasik Geniş", PresetCategories.Classic, "Uzun mesafeler için geniş kollar ve kalın çizgi.",
                Style(16, 3, 9, "#FFFFFF")),
            P("Klasik Açık", PresetCategories.Classic, "Hedefi görünür tutan geniş bir merkez boşluğu.",
                Style(8, 2, 12, "#FFFFFF")),
            P("Klasik Dar", PresetCategories.Classic, "Yakın mesafe hassas nişan için neredeyse boşluksuz.",
                Style(10, 2, 2, "#FFFFFF")),
            P("Klasik Dış Çizgili", PresetCategories.Classic, "Kontrast için siyah dış çizgiyle sarılmış beyaz kollar.",
                Style(10, 2, 6, "#FFFFFF", outline: true, outlineThickness: 1.5)),
            P("Klasik Döndürülmüş", PresetCategories.Classic, "45 derece eğilerek X'e dönen klasik şekil.",
                Style(8, 2, 4, "#FFFFFF", rotation: 45)),

            // Full crosses without a gap
            P("Hassas Artı", PresetCategories.Classic, "Cerrahi hassasiyet için boşluksuz tek piksellik artı.",
                Style(14, 1, 0, "#F2F2F2")),
            P("Uzun Artı", PresetCategories.Classic, "Hafif dokunuşlu, uzatılmış boşluksuz kollar.",
                Style(24, 1.5, 0, "#D8D8D8")),
            P("Pembe Artı", PresetCategories.Classic, "Kişilikli, kalın pembe boşluksuz artı.",
                Style(18, 2, 0, "#FF5C8A")),
            P("İnce Artı", PresetCategories.Classic, "Mümkün olan en temiz görünüm için yarım piksellik ince çizgi.",
                Style(10, 0.5, 0, "#FFFFFF")),

            // T shapes
            P("T Klasik", PresetCategories.TShape, "Tek aşağı sapı olan yatay kollar.",
                Style(8, 2, 3, "#FFFFFF", top: false)),
            P("T Neon", PresetCategories.TShape, "Hızlı hedef bulma için daha geniş neon T.",
                Style(10, 2, 4, "#3DFF8B", top: false)),
            P("T Kompakt", PresetCategories.TShape, "Dar boşluklu küçük camgöbeği T.",
                Style(6, 1.5, 2, "#4DE8FF", top: false)),
            P("T Uzun Sap", PresetCategories.TShape, "Gözü sabitleyen uzun amber sap.",
                Style(14, 2.5, 5, "#FFC24D", top: false)),
            P("Ters T", PresetCategories.TShape, "Farklı bir görsel çapa için yukarı bakan sap.",
                Style(10, 2, 5, "#FFC24D", bottom: false)),
            P("T Dış Çizgili", PresetCategories.TShape, "Keskin siyah konturlu klasik T.",
                Style(9, 2, 4, "#FFFFFF", top: false, outline: true, outlineThickness: 1.5)),
            P("T Noktalı", PresetCategories.TShape, "T kolları ve hassas bir merkez noktası.",
                Style(8, 2, 3, "#3DFF8B", top: false, dot: true, dotSize: 2.5)),

            // Dots
            P("Nokta 2", PresetCategories.Dot, "İki piksellik merkez noktası, başka bir şey yok.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 2)),
            P("Nokta 3 Yeşil", PresetCategories.Dot, "Görünürlük için biraz daha büyük yeşil nokta.",
                Style(0, 0, 0, "#3DFF8B", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 3)),
            P("Nokta 4 Kırmızı", PresetCategories.Dot, "Yumuşak bir iz bırakan iddialı kırmızı nokta.",
                Style(0, 0, 0, "#FF4D5E", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 4)),
            P("Mikro Nokta", PresetCategories.Dot, "Minimum engelleme için minik camgöbeği nokta.",
                Style(0, 0, 0, "#4DE8FF", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 1.5)),
            P("Dış Çizgili Nokta", PresetCategories.Dot, "Kalın siyah hâleli beyaz nokta.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 4, outline: true, outlineThickness: 1.5)),
            P("Nokta Halka", PresetCategories.Dot, "İnce camgöbeği halkanın içinde bir nokta.",
                Style(0, 0, 0, "#4DE8FF", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 2, circle: true, circleDiameter: 20, circleThickness: 1)),
            P("Dolgun Nokta", PresetCategories.Dot, "Kaybolmayı reddeden altı piksellik amber nokta.",
                Style(0, 0, 0, "#FFC24D", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 6)),
            P("Elmas", PresetCategories.Dot, "Elmas gibi görünen küçük 45 derecelik kare.",
                Style(0, 0, 0, "#7CFFB2", left: false, right: false, top: false, bottom: false, square: true, squareSize: 5, squareThickness: 0, rotation: 45)),
            P("Noktalı Kare", PresetCategories.Dot, "Hafif yeşil bir kareyle çerçevelenmiş merkez noktası.",
                Style(0, 0, 0, "#7CFFB2", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 3, square: true, squareSize: 22, squareThickness: 1.5)),

            // Circles
            P("Halka 24", PresetCategories.Circle, "İnce çizgili 24 piksellik camgöbeği halka.",
                Style(0, 0, 0, "#4DE8FF", left: false, right: false, top: false, bottom: false, circle: true, circleDiameter: 24, circleThickness: 1.5)),
            P("Halka 40", PresetCategories.Circle, "Geniş hedefler için büyük beyaz halka.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, circle: true, circleDiameter: 40, circleThickness: 2)),
            P("Halka 14", PresetCategories.Circle, "Merkeze yakın duran küçük yeşil halka.",
                Style(0, 0, 0, "#3DFF8B", left: false, right: false, top: false, bottom: false, circle: true, circleDiameter: 14, circleThickness: 1)),
            P("Halka Nokta", PresetCategories.Circle, "Hassas bir hedef için halka ve nokta birlikte.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 2, circle: true, circleDiameter: 20, circleThickness: 1)),
            P("Dolgun Halka", PresetCategories.Circle, "Gerçek görsel ağırlığa sahip amber halka.",
                Style(0, 0, 0, "#FFC24D", left: false, right: false, top: false, bottom: false, circle: true, circleDiameter: 30, circleThickness: 4)),
            P("Halka Kolları", PresetCategories.Circle, "36 piksellik halkayı kesen kısa kırmızı kollar.",
                Style(4, 1, 18, "#FF4D5E", circle: true, circleDiameter: 36, circleThickness: 1)),
            P("Çift Çerçeve", PresetCategories.Circle, "Üst üste bindirilmiş kare ve daire çerçeveler.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, circle: true, circleDiameter: 32, circleThickness: 1.5, square: true, squareSize: 44, squareThickness: 1)),
            P("Halka Dış Çizgi", PresetCategories.Circle, "Koyu dış konturlu camgöbeği halka.",
                Style(0, 0, 0, "#4DE8FF", left: false, right: false, top: false, bottom: false, circle: true, circleDiameter: 24, circleThickness: 1.5, outline: true, outlineThickness: 1.5)),

            // Squares
            P("Kare 24", PresetCategories.Square, "Temiz yeşil kare çerçeve.",
                Style(0, 0, 0, "#3DFF8B", left: false, right: false, top: false, bottom: false, square: true, squareSize: 24, squareThickness: 1.5)),
            P("Kare 32", PresetCategories.Square, "Daha güçlü çizgili geniş beyaz çerçeve.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, square: true, squareSize: 32, squareThickness: 2)),
            P("Kare 18", PresetCategories.Square, "Dar alanlar için kompakt camgöbeği kare.",
                Style(0, 0, 0, "#4DE8FF", left: false, right: false, top: false, bottom: false, square: true, squareSize: 18, squareThickness: 1)),
            P("Elmas Çerçeve", PresetCategories.Square, "Elmas oluşturan döndürülmüş kare çerçeve.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, square: true, squareSize: 18, squareThickness: 2, rotation: 45)),
            P("Kare Nokta", PresetCategories.Square, "Yeşil karenin içinde hassas bir nokta.",
                Style(0, 0, 0, "#3DFF8B", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 3, square: true, squareSize: 28, squareThickness: 1.5)),
            P("Büyük Kare", PresetCategories.Square, "Geniş ekran netliği için 48 piksellik amber çerçeve.",
                Style(0, 0, 0, "#FFC24D", left: false, right: false, top: false, bottom: false, square: true, squareSize: 48, squareThickness: 2)),
            P("Kare Artı", PresetCategories.Square, "Kare çerçeveyi kesen dört kısa kol.",
                Style(6, 1.5, 9, "#FFFFFF", square: true, squareSize: 24, squareThickness: 1.5)),

            // Minimal
            P("Minimal Nokta", PresetCategories.Minimal, "Ölçülü beyaz bir iğne ucu.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 1.5)),
            P("Minimal Dikey", PresetCategories.Minimal, "Yalnızca iki ince dikey çentik.",
                Style(6, 0.5, 4, "#FFFFFF", left: false, right: false)),
            P("Minimal Çizgi", PresetCategories.Minimal, "İki kısa yatay çizgi.",
                Style(6, 1, 6, "#FFFFFF", top: false, bottom: false)),
            P("Minimal Halka", PresetCategories.Minimal, "Minik 10 piksellik halka.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, circle: true, circleDiameter: 10, circleThickness: 1)),
            P("Minimal Kare", PresetCategories.Minimal, "8 piksellik kare çerçeve.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, square: true, squareSize: 8, squareThickness: 1)),
            P("Minimal Artı", PresetCategories.Minimal, "Geniş boşluklu yumuşak gri artı.",
                Style(8, 1, 3, "#E8E8E8")),

            // Bold
            P("Kalın Artı", PresetCategories.Bold, "Altı piksellik kollar ve boşluk yok. Gözden kaçması imkânsız.",
                Style(24, 6, 0, "#FFFFFF")),
            P("Kalın T", PresetCategories.Bold, "Geniş duruşlu kalın yeşil T.",
                Style(20, 5, 4, "#3DFF8B", top: false)),
            P("Kalın Nokta", PresetCategories.Bold, "İki piksellik siyah dış çizgili büyük beyaz nokta.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 8, outline: true, outlineThickness: 2)),
            P("Kalın Halka", PresetCategories.Bold, "İddialı çizgili mor halka.",
                Style(0, 0, 0, "#B07CFF", left: false, right: false, top: false, bottom: false, circle: true, circleDiameter: 30, circleThickness: 4.5)),
            P("Kalın Kare", PresetCategories.Bold, "Kalın camgöbeği kare çerçeve.",
                Style(0, 0, 0, "#4DE8FF", left: false, right: false, top: false, bottom: false, square: true, squareSize: 30, squareThickness: 4)),
            P("Kalın Artı Dış Çizgi", PresetCategories.Bold, "Siyah dış çizgiyle desteklenmiş kalın beyaz artı.",
                Style(20, 4, 2, "#FFFFFF", outline: true, outlineThickness: 2)),

            // Tactical
            P("Taktik Yeşil", PresetCategories.Tactical, "Yeşil kollar, merkez noktası ve koyu dış çizgi.",
                Style(12, 2, 6, "#3DFF8B", dot: true, dotSize: 2, outline: true, outlineThickness: 1)),
            P("Taktik Amber", PresetCategories.Tactical, "Belirgin dış çizgili geniş amber kollar.",
                Style(14, 2.5, 8, "#FFC24D", outline: true, outlineThickness: 1.5)),
            P("Taktik X", PresetCategories.Tactical, "Dört kolun 45 derece döndürülmesiyle oluşan kırmızı X.",
                Style(12, 2, 3, "#FF4D5E", rotation: 45)),
            P("Taktik T Nokta", PresetCategories.Tactical, "Nokta ve dış çizgili, T biçimli yeşil nişangah.",
                Style(10, 2, 5, "#3DFF8B", top: false, dot: true, dotSize: 2, outline: true, outlineThickness: 1.5)),
            P("Taktik Daire", PresetCategories.Tactical, "Merkez noktalı ince daire.",
                Style(0, 0, 0, "#FFFFFF", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 2, circle: true, circleDiameter: 26, circleThickness: 1.5)),
            P("Taktik Çerçeve", PresetCategories.Tactical, "Parlak merkez noktalı yeşil kare çerçeve.",
                Style(0, 0, 0, "#7CFFB2", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 2, square: true, squareSize: 26, squareThickness: 2)),

            // Colorful
            P("Neon Pembe Halka", PresetCategories.Colorful, "Küçük merkez noktalı canlı pembe halka.",
                Style(0, 0, 0, "#FF4DDB", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 2, circle: true, circleDiameter: 26, circleThickness: 2)),
            P("Neon Mor", PresetCategories.Colorful, "Serin, parıltılı tonda mor nişangah.",
                Style(16, 2, 5, "#B07CFF")),
            P("Neon Misket Limonu", PresetCategories.Colorful, "İnce halkanın içinde misket limonu noktası.",
                Style(0, 0, 0, "#B6FF4D", left: false, right: false, top: false, bottom: false, dot: true, dotSize: 2, circle: true, circleDiameter: 18, circleThickness: 1.5)),
            P("Gün Batımı Turuncu", PresetCategories.Colorful, "Orta boşluklu sıcak turuncu kollar.",
                Style(12, 2.5, 5, "#FF8A3D")),
            P("Buz Mavisi", PresetCategories.Colorful, "Soluk mavi ince nişangah.",
                Style(10, 1.5, 7, "#7CE7FF")),
            P("Macenta Çerçeve", PresetCategories.Colorful, "Canlı macenta kare çerçeve.",
                Style(0, 0, 0, "#FF4DDB", left: false, right: false, top: false, bottom: false, square: true, squareSize: 26, squareThickness: 2))
        };

        for (var i = 0; i < list.Count; i++)
        {
            list[i].SortOrder = i;
            list[i].Style.ClampInPlace();
        }
        return list;
    }

    private static Preset P(string name, string category, string description, CrosshairStyle style) => new()
    {
        Id = $"builtin-{(name.Replace(" ", "-").ToLowerInvariant())}",
        Name = name,
        Category = category,
        Description = description,
        IsBuiltIn = true,
        Style = style
    };

    private static CrosshairStyle Style(
        double length,
        double thickness,
        double gap,
        string color,
        bool left = true,
        bool right = true,
        bool top = true,
        bool bottom = true,
        double rotation = 0,
        bool dot = false,
        double dotSize = 3,
        bool circle = false,
        double circleDiameter = 28,
        double circleThickness = 1.5,
        bool square = false,
        double squareSize = 28,
        double squareThickness = 1.5,
        bool outline = false,
        double outlineThickness = 1)
    {
        return new CrosshairStyle
        {
            ShowLeft = left,
            ShowRight = right,
            ShowTop = top,
            ShowBottom = bottom,
            Length = length,
            Thickness = thickness,
            Gap = gap,
            Rotation = rotation,
            Color = RgbColor.Parse(color),
            ShowCenterDot = dot,
            DotSize = dotSize,
            ShowCircle = circle,
            CircleDiameter = circleDiameter,
            CircleThickness = circleThickness,
            ShowSquare = square,
            SquareSize = squareSize,
            SquareThickness = squareThickness,
            ShowOutline = outline,
            OutlineThickness = outlineThickness,
            OutlineColor = RgbColor.Black
        };
    }
}
