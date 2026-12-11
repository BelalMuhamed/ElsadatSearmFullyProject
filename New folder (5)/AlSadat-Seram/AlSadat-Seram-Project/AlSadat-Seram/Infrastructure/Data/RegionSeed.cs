namespace Infrastructure.Data;

/// <summary>A city as a new database gets it.</summary>
/// <param name="NameAr">Arabic name.</param>
/// <param name="NameEn">English name.</param>
internal sealed record CitySeed(string NameAr, string NameEn);

/// <summary>A governorate as a new database gets it.</summary>
/// <param name="NameAr">Arabic name.</param>
/// <param name="NameEn">English name.</param>
/// <param name="Cities">Its main cities.</param>
internal sealed record GovernorateSeed(string NameAr, string NameEn, IReadOnlyList<CitySeed> Cities);

/// <summary>
/// The 27 governorates of Egypt and their main cities, for an empty database (D101, contract M2 §1.2).
/// An existing one got them from the migration <c>M2Regions</c>; the rest come by import.
/// </summary>
internal static class RegionSeed
{
    /// <summary>Every governorate with its cities.</summary>
    public static readonly IReadOnlyList<GovernorateSeed> Governorates =
    [
        new("القاهرة", "Cairo",
        [
            new("مدينة نصر", "Nasr City"),
            new("مصر الجديدة", "Heliopolis"),
            new("المعادي", "Maadi"),
            new("شبرا", "Shubra"),
            new("وسط البلد", "Downtown Cairo")
        ]),
        new("الجيزة", "Giza",
        [
            new("6 أكتوبر", "6th of October"),
            new("الشيخ زايد", "Sheikh Zayed"),
            new("الدقي", "Dokki"),
            new("المهندسين", "Mohandessin"),
            new("الهرم", "Haram")
        ]),
        new("الإسكندرية", "Alexandria",
        [
            new("سموحة", "Smouha"),
            new("سيدي جابر", "Sidi Gaber"),
            new("ميامي", "Miami"),
            new("المنتزه", "Montaza"),
            new("بولكلي", "Bolkly")
        ]),
        new("الدقهلية", "Dakahlia",
        [
            new("المنصورة", "Mansoura"),
            new("طلخا", "Talkha"),
            new("ميت غمر", "Mit Ghamr")
        ]),
        new("الشرقية", "Sharqia",
        [
            new("الزقازيق", "Zagazig"),
            new("العاشر من رمضان", "10th of Ramadan"),
            new("فاقوس", "Faqous")
        ]),
        new("القليوبية", "Qalyubia",
        [
            new("بنها", "Banha"),
            new("شبرا الخيمة", "Shubra El Kheima"),
            new("قليوب", "Qalyub")
        ]),
        new("الغربية", "Gharbia",
        [
            new("طنطا", "Tanta"),
            new("المحلة الكبرى", "El Mahalla El Kubra"),
            new("كفر الزيات", "Kafr El Zayat"),
            new("زفتى", "Zefta"),
            new("السنطة", "El Santa"),
            new("سمنود", "Samannoud")
        ]),
        new("المنوفية", "Menoufia",
        [
            new("شبين الكوم", "Shebin El Kom"),
            new("منوف", "Menouf"),
            new("أشمون", "Ashmoun"),
            new("مدينة السادات", "Sadat City")
        ]),
        new("البحيرة", "Beheira",
        [
            new("دمنهور", "Damanhur"),
            new("كفر الدوار", "Kafr El Dawwar"),
            new("رشيد", "Rosetta")
        ]),
        new("كفر الشيخ", "Kafr El Sheikh",
        [
            new("كفر الشيخ", "Kafr El Sheikh"),
            new("دسوق", "Desouk"),
            new("بيلا", "Bila")
        ]),
        new("دمياط", "Damietta",
        [
            new("دمياط", "Damietta"),
            new("دمياط الجديدة", "New Damietta"),
            new("رأس البر", "Ras El Bar")
        ]),
        new("بورسعيد", "Port Said",
        [
            new("بورسعيد", "Port Said"),
            new("بورفؤاد", "Port Fouad")
        ]),
        new("الإسماعيلية", "Ismailia",
        [
            new("الإسماعيلية", "Ismailia"),
            new("فايد", "Fayed"),
            new("القنطرة", "Qantara")
        ]),
        new("السويس", "Suez",
        [
            new("السويس", "Suez"),
            new("عتاقة", "Ataqa"),
            new("الأربعين", "Arbaeen")
        ]),
        new("الفيوم", "Fayoum",
        [
            new("الفيوم", "Fayoum"),
            new("طامية", "Tamiya"),
            new("سنورس", "Sinnuris")
        ]),
        new("بني سويف", "Beni Suef",
        [
            new("بني سويف", "Beni Suef"),
            new("ناصر", "Nasser"),
            new("إهناسيا", "Ehnasia")
        ]),
        new("المنيا", "Minya",
        [
            new("المنيا", "Minya"),
            new("مغاغة", "Maghagha"),
            new("بني مزار", "Beni Mazar")
        ]),
        new("أسيوط", "Assiut",
        [
            new("أسيوط", "Assiut"),
            new("ديروط", "Dayrut"),
            new("أبنوب", "Abnoub")
        ]),
        new("سوهاج", "Sohag",
        [
            new("سوهاج", "Sohag"),
            new("أخميم", "Akhmim"),
            new("جرجا", "Girga")
        ]),
        new("قنا", "Qena",
        [
            new("قنا", "Qena"),
            new("نجع حمادي", "Nag Hammadi"),
            new("دشنا", "Dishna")
        ]),
        new("الأقصر", "Luxor",
        [
            new("الأقصر", "Luxor"),
            new("الكرنك", "Karnak"),
            new("إسنا", "Esna")
        ]),
        new("أسوان", "Aswan",
        [
            new("أسوان", "Aswan"),
            new("كوم أمبو", "Kom Ombo"),
            new("إدفو", "Edfu")
        ]),
        new("البحر الأحمر", "Red Sea",
        [
            new("الغردقة", "Hurghada"),
            new("سفاجا", "Safaga"),
            new("القصير", "El Quseir")
        ]),
        new("شمال سيناء", "North Sinai",
        [
            new("العريش", "Arish"),
            new("الشيخ زويد", "Sheikh Zuweid"),
            new("رفح", "Rafah")
        ]),
        new("جنوب سيناء", "South Sinai",
        [
            new("شرم الشيخ", "Sharm El Sheikh"),
            new("دهب", "Dahab"),
            new("نويبع", "Nuweiba")
        ]),
        new("مطروح", "Matrouh",
        [
            new("مرسى مطروح", "Marsa Matrouh"),
            new("الحمام", "El Hamam"),
            new("العلمين", "El Alamein")
        ]),
        new("الوادي الجديد", "New Valley",
        [
            new("الخارجة", "Kharga"),
            new("الداخلة", "Dakhla"),
            new("الفرافرة", "Farafra")
        ])
    ];
}
