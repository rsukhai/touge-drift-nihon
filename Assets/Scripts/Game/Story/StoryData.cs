using System.Collections.Generic;

namespace TougeDrift.Story
{
    public class Line { public string who, portrait, text; public Line(string w, string p, string t) { who = w; portrait = p; text = t; } }
    public class Scene { public string id, title, bg; public List<Line> lines = new List<Line>(); }

    /// <summary>Dialogue inserts (docs/10_pivot2d/design/story_2d.md, shortened). Shown once per profile; flag = "story_" + id.</summary>
    public static class StoryData
    {
        static readonly Dictionary<string, Scene> scenes = new Dictionary<string, Scene>();

        static Scene S(string id, string title, string bg, params Line[] lines) { var s = new Scene { id = id, title = title, bg = bg }; s.lines.AddRange(lines); scenes[id] = s; return s; }
        static Line L(string who, string p, string t) { return new Line(who, p, t); }

        static StoryData()
        {
            S("prologue", "ГАРАЖ", "bg_neon_city",
                L("ОКІ", "oki", "Ти схожий на нього. Очі — як у нього, коли він лізе під капот."),
                L("РЕН", "ren", "Я приїхав продати гараж, Окі-сан. Не залишатись."),
                L("ОКІ", "oki", "Продати можна. Але спершу — завести. Іди сюди."),
                L("ОКІ", "oki", "Накамура дав вісім тижнів: 60 000 єн, по 7 500 щотижня. Кожна гонка — одна ніч."),
                L("ОКІ", "oki", "Він ще їздить. Гора пам'ятає його шини. І ось — батькові касети."),
                L("ДАЙСУКЕ", "", "Не дивись на поворот. Дивись туди, куди хочеш потрапити."));
            S("race_01", "ТОФУ", "bg_sakura",
                L("КЕНДЗІ", "kenji", "Ти не боїшся гори. Добре. Але боїшся втратити — це видно."), L("РЕН", "ren", "Я ще вчуся."),
                L("КЕНДЗІ", "kenji", "Тоді вчись у Айко. Вона на доках. Тільки не кажи, що я тебе послав."),
                L("МІКА", "mika", "Haruka FM, нічний випуск: у долині новий AE86. Нехай хтось скаже Привиду..."));
            S("race_02", "ТОЧНІСТЬ", "bg_neon_city",
                L("АЙКО", "aiko", "Ти не рахуєш, але відчуваєш. Це рідкість."), L("РЕН", "ren", "Батько казав: дивись, куди хочеш потрапити."),
                L("АЙКО", "aiko", "Дайсуке Тачібана... Його ім'я є в старому списку Харуки. Привид шукає саме тебе."),
                L("АЙКО", "aiko", "Рю чекає на Шуто. Не дай йому запалити тебе."));
            S("race_03", "ДОЩ", "bg_neon_city",
                L("РЮ", "ryu", "Ти тримаєш кут навіть у воді... Не очікував."), L("РЕН", "ren", "Просто не відводив погляд."),
                L("РЮ", "ryu", "Я боявся програти — не тобі. Тому, що не вмію зупинитись."),
                L("МІКА", "mika", "Нова подія: склад Ебісу, день. Горо запрошує."));
            S("race_04", "ТИША ЕБІСУ", "bg_sakura",
                L("ГОРО", "goro", "Твоє коло було чистим. Як у нього."), L("РЕН", "ren", "Ви знали мого батька. Чому не сказали раніше?"),
                L("ГОРО", "goro", "Десять років тому Дайсуке й Сіро їхали tandem на горі. Туман. Удар."),
                L("ГОРО", "goro", "Сіро виїхав. Тепер їздить лише на світанку. Він тобі не ворог. Але він чекає."));
            S("race_05_pre", "СВІТАНОК", "bg_sakura",
                L("ОКІ", "oki", "Підвіску, шини, масло — я перевірив. Далі — твоє."), L("МІКА", "mika", "Haruka FM у прямому ефірі. Хочеш — вимкну мікрофон."),
                L("РЕН", "ren", "Хай чують."), L("СІРО", "shiro", "Ти приїхав. Нехай гора судить."));
            S("race_05", "КАСЕТА", "bg_title_fuji",
                L("СІРО", "shiro", "Я десять років чекав, що хтось поїде так, як він. Ось його касета. Слухай."),
                L("ДАЙСУКЕ", "", "Рен — гори не вимагають перемог. Вони просять пам'яті."), L("РЕН", "ren", "Він знав, що не повернеться..."),
                L("СІРО", "shiro", "Він знав, що ти приїдеш. Тепер гора твоя."), L("РЕН", "ren", "Тоді поїхали ще раз."));
            // ---- endings after beating Shiro: by the debt (DebtRules.EndingFor) ----
            S("ending_legacy", "СПАДОК", "bg_title_fuji",
                L("ОКІ", "oki", "Останній платіж прийшов учора. Накамура навіть не торгувався."),
                L("РЕН", "ren", "Гараж наш, Окі-сан. Без боргів."),
                L("ОКІ", "oki", "Не наш — твій. Дайсуке повісив би вивіску рівно. Повісь ти."),
                L("МІКА", "mika", "Haruka FM: «Tachibana Tofu & Motors» знову відчинено. Черга з самого ранку!"));
            S("ending_scene", "СЦЕНА ЗА ТЕБЕ", "bg_sakura",
                L("ОКІ", "oki", "На останні платежі грошей не вистачило... але сцена скинулась."),
                L("КЕНДЗІ", "kenji", "Тофу-крамниця дала, Айко порахувала, Горо доклав. Ти нам нічого не винен."),
                L("РЕН", "ren", "Винен. Тепер я їжджу за весь гараж."),
                L("ОКІ", "oki", "Оце вже схоже на Тачібану."));
            S("ending_sold", "ПРОДАНА ВИВІСКА", "bg_neon_city",
                L("ОКІ", "oki", "Накамура забрав вивіску. Прострочки... я не встиг тебе зупинити."),
                L("РЕН", "ren", "Гараж — не вивіска. AE86 лишився. Гора лишилась."),
                L("СІРО", "shiro", "Твій батько теж починав без гаража. Лише з дорогою."),
                L("ОКІ", "oki", "Тоді відкриємо новий. Під моїм навісом два місця знайдеться."));
            // ---- Act IV «Гора» (docs/10_pivot2d/design/story_act4.md) ----
            S("race_06_pre", "СОВА", "bg_neon_city",
                L("МІКА", "mika", "Знайомся: Юна, моя молодша сестра. Нічна кур'єрка, найшвидша на перевалі Акено."),
                L("ЮНА", "yuna", "Гору тобі віддали за одну дуель. Я хочу побачити, чи ти вмієш вести, а не лише наздоганяти."),
                L("РЕН", "ren", "Тандем?"),
                L("ЮНА", "yuna", "Два заїзди. Спершу ведеш ти. Не озирайся — я буду поруч."));
            S("race_06", "ВЕСТИ ГОРУ", "bg_sakura",
                L("ЮНА", "yuna", "Ти не тікав від мене — ти мене вів. Таке я бачила лише на старих касетах."),
                L("РЕН", "ren", "Сіро казав: гора просить пам'яті. Я просто їду так, як пам'ятаю."),
                L("МІКА", "mika", "Haruka FM, термінова новина: Накамура-груп оголосила курорт на Харуці. Перевал закривають на будівництво."),
                L("ЮНА", "yuna", "Кайто Накамура. Він купує все, що не може обігнати."));
            S("race_07_pre", "КУРОРТ", "bg_neon_city",
                L("КАЙТО", "kaito", "Гараж ти врятував. Гору — ні. Земля наша, папери підписані."),
                L("РЕН", "ren", "У сцени своє правило: хто виграє на дорозі, той і вирішує, що з нею буде."),
                L("КАЙТО", "kaito", "Правила пишуть ті, хто платить. Але гаразд: мій майданчик, моя бригада. Спробуй доїхати цілим."),
                L("ОКІ", "oki", "Він таранитиме. Бережи машину — і не дивись на нього, дивись на вихід."));
            S("race_07", "ГОРА ПАМ'ЯТАЄ", "bg_title_fuji",
                L("КАЙТО", "kaito", "Дядько казав, що дрифт — для тих, хто не вміє рахувати..."),
                L("РЕН", "ren", "А мій батько казав: дивись туди, куди хочеш потрапити. Не на суперника."),
                L("МІКА", "mika", "Haruka FM: будівництво курорту зупинено. Перевал Акено й Харука лишаються відкритими."),
                L("ЮНА", "yuna", "Тепер ти ведеш цю гору, Тачібана."), L("РЕН", "ren", "Тоді поїхали разом."));
        }

        /// <summary>Scene key of a track id: "race_01_touge_down" -> "race_01" (the scenes are keyed by the event number).</summary>
        public static string KeyFor(string trackId) { return !string.IsNullOrEmpty(trackId) && trackId.StartsWith("race_") && trackId.Length > 7 ? trackId.Substring(0, 7) : trackId; }

        /// <summary>Scene by exact key ("race_01", "race_05_pre"). Callers pass KeyFor(trackId): the full track id used to be passed as is,
        /// so the post-race scenes never matched. No fallback on purpose: "race_01_pre" must not find the post-race "race_01".</summary>
        public static Scene Get(string id) { Scene s; return id != null && scenes.TryGetValue(id, out s) ? s : null; }
        public static string Flag(string id) { return "story_" + id; }
        /// <summary>Every scene id (tests check their text).</summary>
        public static System.Collections.Generic.IEnumerable<string> Ids { get { return scenes.Keys; } }
    }
}
