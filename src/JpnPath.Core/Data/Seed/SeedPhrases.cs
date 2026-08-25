using JpnPath.Core.Domain.Enums;
using JpnPath.Core.Models;

namespace JpnPath.Core.Data.Seed;

/// <summary>
/// Practical phrases in Japanese, romaji, English and Burmese. Official Japanese
/// terminology is kept as written rather than paraphrased.
/// </summary>
public static class SeedPhrases
{
    public static IReadOnlyList<PhraseEntry> All() =>
    [
        // ------------------------------------------------------------- City hall
        new()
        {
            Key = "phrase.cityhall.register-residence",
            Category = PhraseCategory.CityHall,
            Japanese = "住民登録をしたいです。",
            Romaji = "Juumin touroku o shitai desu.",
            English = "I would like to register my residence.",
            Burmese = "နေထိုင်သူ မှတ်ပုံတင်လုပ်ချင်ပါတယ်။",
            SortOrder = 10
        },
        new()
        {
            Key = "phrase.cityhall.which-counter",
            Category = PhraseCategory.CityHall,
            Japanese = "どの窓口に行けばいいですか。",
            Romaji = "Dono madoguchi ni ikeba ii desu ka.",
            English = "Which counter should I go to?",
            Burmese = "မည်သည့် ကောင်တာသို့ သွားရမလဲ။",
            SortOrder = 20
        },
        new()
        {
            Key = "phrase.cityhall.english-form",
            Category = PhraseCategory.CityHall,
            Japanese = "英語の書類はありますか。",
            Romaji = "Eigo no shorui wa arimasu ka.",
            English = "Do you have the form in English?",
            Burmese = "အင်္ဂလိပ်ဘာသာ ဖောင် ရှိပါသလား။",
            SortOrder = 30
        },
        new()
        {
            Key = "phrase.cityhall.my-number",
            Category = PhraseCategory.CityHall,
            Japanese = "マイナンバーについて教えてください。",
            Romaji = "Mai nanbaa ni tsuite oshiete kudasai.",
            English = "Please tell me about My Number.",
            Burmese = "မိုင်နံပါတ် အကြောင်း ရှင်းပြပေးပါ။",
            SortOrder = 40
        },

        // ------------------------------------------------------------- Bank
        new()
        {
            Key = "phrase.bank.open-account",
            Category = PhraseCategory.Bank,
            Japanese = "口座を開設したいです。",
            Romaji = "Kouza o kaisetsu shitai desu.",
            English = "I would like to open an account.",
            Burmese = "ဘဏ်အကောင့် ဖွင့်ချင်ပါတယ်။",
            SortOrder = 50
        },
        new()
        {
            Key = "phrase.bank.what-documents",
            Category = PhraseCategory.Bank,
            Japanese = "必要な書類は何ですか。",
            Romaji = "Hitsuyou na shorui wa nan desu ka.",
            English = "Which documents do I need?",
            Burmese = "လိုအပ်သော စာရွက်စာတမ်း ဘာများလဲ။",
            SortOrder = 60
        },

        // ------------------------------------------------------------- Hospital
        new()
        {
            Key = "phrase.hospital.i-am-sick",
            Category = PhraseCategory.Hospital,
            Japanese = "体調が悪いです。",
            Romaji = "Taichou ga warui desu.",
            English = "I am not feeling well.",
            Burmese = "နေမကောင်းပါ။",
            SortOrder = 70
        },
        new()
        {
            Key = "phrase.hospital.insurance-card",
            Category = PhraseCategory.Hospital,
            Japanese = "健康保険証です。",
            Romaji = "Kenkou hokenshou desu.",
            English = "Here is my health insurance card.",
            Burmese = "ဒါက ကျွန်ုပ်၏ ကျန်းမာရေး အာမခံ ကတ်ပါ။",
            SortOrder = 80
        },
        new()
        {
            Key = "phrase.hospital.pain-here",
            Category = PhraseCategory.Hospital,
            Japanese = "ここが痛いです。",
            Romaji = "Koko ga itai desu.",
            English = "It hurts here.",
            Burmese = "ဒီနေရာ နာပါတယ်။",
            SortOrder = 90
        },

        // ------------------------------------------------------------- Workplace
        new()
        {
            Key = "phrase.workplace.greeting",
            Category = PhraseCategory.Workplace,
            Japanese = "よろしくお願いします。",
            Romaji = "Yoroshiku onegai shimasu.",
            English = "I look forward to working with you.",
            Burmese = "ကူညီပေးပါရန် မေတ္တာရပ်ခံပါတယ်။",
            SortOrder = 100
        },
        new()
        {
            Key = "phrase.workplace.please-repeat",
            Category = PhraseCategory.Workplace,
            Japanese = "もう一度お願いできますか。",
            Romaji = "Mou ichido onegai dekimasu ka.",
            English = "Could you say that again, please?",
            Burmese = "နောက်တစ်ခါ ပြောပေးနိုင်ပါသလား။",
            SortOrder = 110
        },
        new()
        {
            Key = "phrase.workplace.taking-leave",
            Category = PhraseCategory.Workplace,
            Japanese = "本日は休みをいただきたいです。",
            Romaji = "Honjitsu wa yasumi o itadakitai desu.",
            English = "I would like to take leave today.",
            Burmese = "ဒီနေ့ ခွင့်ယူချင်ပါတယ်။",
            SortOrder = 120
        },

        // ------------------------------------------------------------- Apartment
        new()
        {
            Key = "phrase.apartment.looking-for-room",
            Category = PhraseCategory.Apartment,
            Japanese = "部屋を探しています。",
            Romaji = "Heya o sagashite imasu.",
            English = "I am looking for a room.",
            Burmese = "အခန်း ရှာနေပါတယ်။",
            SortOrder = 130
        },
        new()
        {
            Key = "phrase.apartment.monthly-rent",
            Category = PhraseCategory.Apartment,
            Japanese = "家賃はいくらですか。",
            Romaji = "Yachin wa ikura desu ka.",
            English = "How much is the rent?",
            Burmese = "အခန်းလခ ဘယ်လောက်လဲ။",
            SortOrder = 140
        },

        // ------------------------------------------------------------- Train station
        new()
        {
            Key = "phrase.station.how-to-get-to",
            Category = PhraseCategory.TrainStation,
            Japanese = "この駅へはどう行きますか。",
            Romaji = "Kono eki e wa dou ikimasu ka.",
            English = "How do I get to this station?",
            Burmese = "ဒီဘူတာသို့ ဘယ်လိုသွားရမလဲ။",
            SortOrder = 150
        },
        new()
        {
            Key = "phrase.station.commuter-pass",
            Category = PhraseCategory.TrainStation,
            Japanese = "定期券を買いたいです。",
            Romaji = "Teikiken o kaitai desu.",
            English = "I would like to buy a commuter pass.",
            Burmese = "အခွင့်အလမ်း လက်မှတ် ဝယ်ချင်ပါတယ်။",
            SortOrder = 160
        },

        // ------------------------------------------------------------- Immigration
        new()
        {
            Key = "phrase.immigration.status-question",
            Category = PhraseCategory.Immigration,
            Japanese = "在留資格について相談したいです。",
            Romaji = "Zairyuu shikaku ni tsuite soudan shitai desu.",
            English = "I would like to ask about my status of residence.",
            Burmese = "နေထိုင်ခွင့် အခြေအနေ အကြောင်း တိုင်ပင်ချင်ပါတယ်။",
            SortOrder = 170
        },
        new()
        {
            Key = "phrase.immigration.submit-application",
            Category = PhraseCategory.Immigration,
            Japanese = "申請書を提出したいです。",
            Romaji = "Shinseisho o teishutsu shitai desu.",
            English = "I would like to submit an application.",
            Burmese = "လျှောက်လွှာ တင်ချင်ပါတယ်။",
            SortOrder = 180
        },

        // ------------------------------------------------------------- Emergency
        new()
        {
            Key = "phrase.emergency.help",
            Category = PhraseCategory.Emergency,
            Japanese = "助けてください。",
            Romaji = "Tasukete kudasai.",
            English = "Please help me.",
            Burmese = "ကူညီပါ။",
            SortOrder = 190
        },
        new()
        {
            Key = "phrase.emergency.call-ambulance",
            Category = PhraseCategory.Emergency,
            Japanese = "救急車を呼んでください。",
            Romaji = "Kyuukyuusha o yonde kudasai.",
            English = "Please call an ambulance.",
            Burmese = "လူနာတင်ကား ခေါ်ပေးပါ။",
            SortOrder = 200
        },
        new()
        {
            Key = "phrase.emergency.i-do-not-speak-japanese",
            Category = PhraseCategory.Emergency,
            Japanese = "日本語がわかりません。",
            Romaji = "Nihongo ga wakarimasen.",
            English = "I do not understand Japanese.",
            Burmese = "ဂျပန်စာ နားမလည်ပါ။",
            SortOrder = 210
        }
    ];
}
