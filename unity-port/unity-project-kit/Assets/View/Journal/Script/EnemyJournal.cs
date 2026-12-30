// The enemy pages of the journal (#107): what the journal knows of each enemy, cut by 開示度 into the
// rows a page shows. The words are enemy_document/enemy_roster_v4.md's 「手記」 of each enemy (the cards
// lane's; v4.24): §2.1〜§3.3 for the normal seven and the three elites, §4.6 / §5.6 / §6.7 / §7.13 for
// the bosses. When the roster's 手記 changes, copy it here; the roster is the source.
//
// The roster gives each enemy four sentences (間合い 0 / 1〜2 / 3 以上 / 弱点; roster §1.1:
// 「開示度 2 で全部見える」). A boss also has its adaptations, whose 「条件（手記の文）」 column the roster
// writes on the page at 開示度 2 (roster §1.5; the tables of §4.4 / §5.4 / §6.4 / §7.11). The cut
// (dungeon_exploration_v4.md §6.11): an encounter (開示度 1) opens the three range rows, the moves the
// player has seen; observation or the survey (開示度 2) adds the favoured range, the weakness and a
// boss's adaptation conditions, which are the reading of those moves. At 開示度 0 every row reads 「？」.
//
// #713: the player's notes about the enemy come last, read only (battle_ui_ux_v2.md §2.4). They are the player's
// own, so they read at any 開示度; in a battle the row ends on 「戦闘中は書けない」.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Journal
{
    /// <summary>One enemy's journal text, as the roster writes it.</summary>
    public sealed class EnemyJournalEntry
    {
        public EnemyJournalEntry(string id, string name, string favouredGap, string atGapZero, string atGapOneToTwo, string atGapThreePlus, string weakness, params string[] adaptations)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("an entry needs the roster id", nameof(id));
            Id = id;
            Name = name ?? "";
            FavouredGap = favouredGap ?? "";
            AtGapZero = atGapZero ?? "";
            AtGapOneToTwo = atGapOneToTwo ?? "";
            AtGapThreePlus = atGapThreePlus ?? "";
            Weakness = weakness ?? "";
            Adaptations = (adaptations ?? Array.Empty<string>()).Select(a => a ?? "").ToArray();
        }

        /// <summary>The roster id (roster §1.8), the same as BattleCore.Enemies and DungeonCore.LayerEncounters.</summary>
        public string Id { get; }

        public string Name { get; }

        /// <summary>得意な間合い, as the roster's heading writes it (「0」「1〜2」「2 以上」).</summary>
        public string FavouredGap { get; }

        public string AtGapZero { get; }

        public string AtGapOneToTwo { get; }

        public string AtGapThreePlus { get; }

        public string Weakness { get; }

        /// <summary>
        /// A boss's adaptation conditions: the roster's 「条件（手記の文）」 column in the table's order,
        /// without the quote marks. Empty for an enemy with no adaptation.
        /// </summary>
        public IReadOnlyList<string> Adaptations { get; }
    }

    public static class EnemyJournal
    {
        /// <summary>An encounter opens the rows of what the enemy does at each range.</summary>
        public const int MovesDisclosure = 1;

        /// <summary>Observation or the survey opens the favoured range, the weakness and a boss's adaptation conditions.</summary>
        public const int WeaknessDisclosure = 2;

        public const string GapZeroLabel = "間合い 0";

        public const string GapOneToTwoLabel = "間合い 1〜2";

        public const string GapThreePlusLabel = "間合い 3 以上";

        public const string FavouredGapLabel = "得意な間合い";

        public const string WeaknessLabel = "弱点";

        /// <summary>The last row of a page: the player's notes about the enemy, read only.</summary>
        public const string MemoLabel = "自分のメモ";

        /// <summary>battle_ui_ux_v2.md §2.4: how the notes' row ends in a battle.</summary>
        public const string MemoLocked = "戦闘中は書けない";

        /// <summary>An adaptation row reads 「適応 1」「適応 2」…, in the roster's order.</summary>
        public const string AdaptationLabel = "適応";

        /// <summary>An enemy page's id: 「enemy-」 and the roster id.</summary>
        public static string PageId(string enemyId) => "enemy-" + enemyId;

        /// <summary>
        /// The eighteen the roster gives a 手記 to and the game can meet, by rank: the normal ten (§2), the
        /// three elites (§3), layer 1's boss (§17.1), the three bosses (§4〜§6) and 竜王 (§12). A parasite has
        /// no page of its own: its host's page says what comes out. The eight of §8 have no
        /// id yet and no 手記.
        /// </summary>
        public static readonly IReadOnlyList<EnemyJournalEntry> All = new[]
        {
            new EnemyJournalEntry(
                "polearm_warped", "錆槍の竜兵", "1〜2",
                "柄尻で 1 マス押し返す。1 マス下がっても届く。Guard が無いと重い。後ろが端なら壁にも当たる",
                "払い斬り。間合い 3 まで届き、1 マス下がっても当たる",
                "踏み込んで突いてくる。間合い 4 まで届く",
                "払い斬りは隣に届かないので、予兆を見て隣へ入る。踏み込み突きは間合い 1 以下に届かない。押し込みは 2 マス離れれば避けられ、鈍足を付けると押し返されない。Guard を残して受けてもよい"),
            new EnemyJournalEntry(
                "shadow_hound", "瘴牙の走竜", "0",
                "噛みつき。1 マス下がっても届き、出血が 1 スタック残る",
                "跳びかかって隣まで詰める。間合い 3 まで届く。その後は俊敏で 1 マス追ってくる",
                "間合い 3 までは跳びかかり、それより遠ければ駆け寄って 2 マス詰める",
                "離れても 1 ターンで詰められる。跳びかかりは隣に届かないので、予兆を見て隣へ入れば空振りになる。噛みつきは 2 マス離れれば届かないが、俊敏が付いていると 1 マス追ってくるので、3 マス離れるか Guard で受ける"),
            new EnemyJournalEntry(
                "rusted_revenant", "瘴甲の竜兵", "0",
                "大振り。こちらのスタミナが少ないと重くなる",
                "押し込みで当てながら 1 マス寄る",
                "開幕に鉄の身を置き、のし歩いて寄る",
                "鉄の身を置く前の 1 ターンが最も柔らかい。大振りは隣にしか届かないので、予兆を見て 1 マス下がれば空振りになる。下がっても押し込みとのし歩きで戻ってくるので、戻った直後の 1 ターンで叩く。崩しでスタミナを削ると大振りを出せない"),
            new EnemyJournalEntry(
                "crossbow_hunter", "灰弩の竜兵", "2〜3",
                "蹴り離して 2 マス押し返す",
                "撃ってから 1 マス下がる",
                "弩。威圧が付いて次の一手が 3 下がる",
                "弩は 2 以上ならどこへでも届き、下がっても逃げられない。予兆を見て 1 以下へ詰めれば空振りになる。詰めても蹴り離されるので、押し返された次のターンに戻れるよう、前へ出る札を 1 枚は手札に残す。右端に追い詰めれば、退き撃ちで下がれなくなる"),
            new EnemyJournalEntry(
                "mist_archer", "燐弓の竜兵", "2〜3",
                "靄に溶けて 2 マス弾く",
                "同じく靄に溶ける。2 マス空けていれば弾かれず、Guard が付くだけ",
                "靄の矢。3 以上だと +5 で、疲労が付いて回復が減る",
                "矢は 2 以上ならどこへでも届き、下がるほど重い。予兆を見て 1 以下へ入れば空振りになるが、靄に溶けるで弾き返される。間合い 2 に留まって、1〜2 に届く札で削るのが近道。HP 72"),
            new EnemyJournalEntry(
                "twin_blade_warped", "燐刃の竜兵", "0",
                "二段斬り。続けて 2 回斬ってくる",
                "踏み込み斬りで隣まで詰める",
                "刃を十字に構えたまま 2 マス詰めてくる。スタミナに余裕があれば見切りが付く",
                "二段斬りは隣にしか届かない。予兆を見て 1 マス下がれば空振りになる。十字受けの見切りは、待っても消えない。竜兵の Guard が受け止めた一撃に、受け止めた分の半分を返してくる。返すたびに 1 つ減る。返る量は竜兵の Guard で決まるので、重い札で殴っても増えない"),
            new EnemyJournalEntry(
                "polearm_crystal", "晶槍の竜兵", "1〜2",
                "突いてから 2 マス退く。Guard が無いと +3",
                "大穂の突き。重いが毎ターンは出せない",
                "突き進んで 2 マス詰めてくる。3 以上だと +3",
                "大穂の突きは隣に届かない。予兆を見て隣へ入れば空振りになる。隣に入ると引き突きで退かれるので、退いた先へ届く札を残しておく。右端へ押し込めば退けなくなる。押す / 引くが効く"),
            new EnemyJournalEntry(
                "sprout_stag", "瘴角の芽鹿", "1〜2",
                "角でかち上げて 1 マス押し返す。1 マス下がっても届く",
                "角突き。間合い 3 まで届き、毎ターン来る",
                "突っ込んで 2 マス詰める。間合い 4 まで届く",
                "角突きも突っ込みも隣に届かない。予兆を見て隣へ入れば空振りになる。倒すと、角の芽が抜け出して隣へ跳ねてくるので、届く札とスタミナを残しておく。隣でターンを始めると、根に絡まれて回復が 1 減る"),
            new EnemyJournalEntry(
                "mushroom_folk", "茸の小人", "2〜3",
                "胞子をまいて、後ろへ 2 マス跳ねる。跳ねない番は杖で叩く",
                "胞子の煙で疲れさせ、胞子玉を投げてくる",
                "胞子玉。4 マス先まで届く。続けては投げず、間に 1 マス寄ってくる",
                "隣へ入れば胞子玉は届かない。離れていると投げられ続けるので、前へ出る札で詰める。跳ねたあとは次に胞子玉が来るので、追って隣へ入る。右端へ押し込めば逃げられなくなる。押す / 引くが効く"),
            new EnemyJournalEntry(
                "forest_slime", "森のスライム", "0",
                "のしかかりが重い。1 マス下がっても届くが、続けては来ない",
                "体を伸ばして打ってくる。間合い 3 まで届く",
                "からめて 2 マス引き寄せる。続けては来ず、間に傷をふさぎながら 1 マス寄る",
                "のしかかりは 2 マス離れれば空振りになる。引き寄せは間合い 1 以下に届かない。長く離れると傷がふさがるので、1〜2 に留まって届く札で削る。押す / 引くが効く"),
            new EnemyJournalEntry(
                "snare_bloom", "捕り花", "0",
                "花の口で噛む。重い。1 マス下がっても届くが、続けては来ない",
                "蔓で 2 マス引き寄せる。続けては来ず、間は蔓で打ってくる",
                "蔓で 2 マス引き寄せる。5 マス先まで届く。間は花びらを閉じて身を守る",
                "自分からは動かない。引き寄せたあとに噛みついてくるので、引かれたら 2 マス下がるか、Guard を残す。引き寄せは隣には届かない。噛みつきの次は必ず軽い攻撃になるので、その番に隣で斬る。押す / 引くが効く"),
            new EnemyJournalEntry(
                "great_moth", "大きな蛾", "1 以上",
                "鱗粉をまいて、後ろへ 2 マス逃げる。逃げない番は鱗粉を落とすだけ",
                "羽に風をため、次に大きく羽ばたく。どこにいても届く",
                "羽に風をため、次に大きく羽ばたく。どこにいても届く",
                "ためた次の羽ばたきは 1.5 倍で、間合いでは避けられない。ためている番に隣へ入ると、逃げながらの軽い攻撃にためた力を使ってしまう。入れないときは Guard を残す。右端へ押し込めば逃げられなくなる。押す / 引くが効く"),
            new EnemyJournalEntry(
                "twig_imp", "枝の小鬼", "0",
                "枝で突く。軽いが、毎ターン来る",
                "跳びついて 2 マス詰める。間合い 3 まで届く",
                "2 マス跳ね寄る",
                "1 体は弱いが、仲間と一緒に来る。数が多いほど痛いので、敵全体に当たる札でまとめて削るか、1 体ずつ先に倒す。押す / 引くが効く"),
            new EnemyJournalEntry(
                "forest_pelter", "はじけ種", "1 以上",
                "小さく弾けて、後ろへ 1 マス跳びのく。続けては来ず、間は殻を閉じる",
                "種を飛ばす。軽いが、毎ターン来る",
                "種を放る。6 マス先まで届く。続けては来ず、間に 1 マス転がり寄る",
                "1 体は弱いが、仲間の後ろから届く。隣へ入ると種を飛ばせなくなる。引く札で手前へ寄せるか、敵全体に当たる札でまとめて削る。押す / 引くが効く"),
            new EnemyJournalEntry(
                "forest_piper", "柳の巫", "1 以上",
                "歌で味方を強める。続けては来ず、間は味方に Guard を付ける。1 体になると枝で払う",
                "歌で味方を強める。続けては来ず、間は味方に Guard を付ける。1 体になると枝で払う",
                "歌で味方を強める。続けては来ず、間に 1 マス漂い寄る",
                "自分ではほとんど戦わない。歌の次のターンは、強められた味方の攻撃が 1.5 倍になるので、その攻撃を間合いで空振りさせるか、Guard を残す。先に倒すと、残りの敵が楽になる。押す / 引くが効く"),
            new EnemyJournalEntry(
                "forest_hexer", "霧吐きの大蛙", "1 以上",
                "だるい霧で疲労を付ける。続けては来ず、間は舌で打つ",
                "だるい霧で疲労を付ける。続けては来ず、間は舌で打つ",
                "重い霧で鈍足を付ける。続けては来ず、間に 2 マス跳ね寄る",
                "1 体ずつの攻撃は軽いが、鈍足と疲労が付いたところを仲間に狙われる。遠いと鈍足、近いと疲労になる。舌は間合い 3 まで届く。先に倒すか、霧の来ない番に動く。押す / 引くが効く"),
            new EnemyJournalEntry(
                "armored_warden", "鉄壁の門竜", "0",
                "打ち下ろしで崩し、盾打ちで鈍足。隣にいると崩しが 1 増える",
                "盾で押し出ながら寄ってくる",
                "鉄壁を置いてから、盾を掲げて寄ってくる",
                "押しても引いても動かない（大きさ 2）。鉄壁を置く前に叩く。盾打ちは隣にしか届かないので、予兆を見て 1 マス下がれば鈍足を避けられる。鈍足が付いた後は 1 マスでは下がれないので、下がるなら最初の盾打ちの前に。打ち下ろしは 1 マス下がっても届くので、Guard を残して受ける。2 手目はいつも列 1"),
            new EnemyJournalEntry(
                "pack_alpha", "統牙の長竜", "0",
                "引き裂き。出血が残る。続けて 1 マス押しやられ、鈍足が付く",
                "飛びかかって詰める。2 マス空いていると +5",
                "狩りの構えを置いてから、飛びかかってくる",
                "引き裂きは隣にしか届かない。予兆を見て 1 マス下がれば空振りになる。ただし飛びかかりは 1〜3 に届くので、下がり過ぎると +5 で詰められる。1 マスだけ空けて受け、端へ押しやられる前に前へ出る。押す / 引くが効く"),
            new EnemyJournalEntry(
                "polearm_unyielding", "不退の槍竜", "1〜2",
                "柄で 2 マス突き放してから突く。後ろが端だと壁に当たる",
                "長穂の突き。2 手目は甲で受けるだけ",
                "穂先を据えてから、穂で 2 マス掛け寄せる。掛け寄せた後は突いてくる",
                "1〜2 に立っていると突きは 1 回だけで、もう 1 手は守りになる。1〜2 に届く札で削るのが近道。突き放しと掛け寄せは鈍足で 1 マスに減る。掛け寄せが 1 マスになれば、5 から引かれても突きが届かない。隣へ入るのは後ろに 2 マス空いているときだけにする。押す / 引くが効く"),
            new EnemyJournalEntry(
                "vine_crown_stag", "蔓冠の大鹿", "1〜2",
                "大角の薙ぎが重い。間合い 2 まで届くが、続けては来ない",
                "枝角で突いてくる。間合い 3 まで届く。種を宿されたら、次の攻撃は Guard で全部防ぐ",
                "角を低くして突進し、2 マス詰める。間の番は光の種を飛ばし、朝霧に溶ける",
                "枝角も突進も隣に届かない。朝霧も、間合い 1 まで近づけば効かない。大角の薙ぎは 3 マス離れれば空振りになる。倒れると、葉と光の粒が抜け出して隣へ寄ってくる。余力を残しておく",
                "隣で 2 ターン過ごすと、蹴って離してくる"),
            new EnemyJournalEntry(
                "miasma_priest", "大黒蛇 セルク", "2 以上",
                "鎌首の打ち込み。隣では +5。2 ターン居続けると払いのけで 2 マス押し返す。Guard を切らすと払いのけが重い",
                "瘴気の矢。疲労が付く。2 マス空けていると縛りの言葉も届き、次のターンは移動の効果が止まる。縛りは 1 ターンおきにしか来ない",
                "瘴気の儀と帳。儀式は最大スタミナを削る。帳は相手が 2 マス以上離れているときだけ効く。離れていても瘴気の矢は届き、3 マス以上空けると重くなる",
                "儀式と言葉は 2〜4 にしか届かない。1 以下へ入れば空振りし、帳も止まる。セルクは動かないので、間合いは自分の足で決められる。ただし隣に 2 ターン居続けると払いのけが先頭に来るので、1 マス空けて戦う。アタックを 3 回続けると帳を張り直すので、その隙に動く。HP 70 から儀式が増える",
                "アタックを 3 回続けて受けると、とぐろを締めて帳を張り直す",
                "Guard を 9 以上で 2 ターン受け続けると、崩しを狙う",
                "隣に 2 ターン居続けると、払いのけで押し返す",
                "HP が半分を切ると、儀式を毎フェーズ行う"),
            new EnemyJournalEntry(
                "abyss_angler", "獄竜 ガルド", "0",
                "引きずり込みが重い。鉤爪が乗っていると更に +3。呼び声で深みが付き、隣にいる間は回復が減る",
                "手繰り寄せて隣まで引く。鈍足が付く",
                "鉤縄と手繰り寄せ。鉤縄を受けると後ろへ下がる手が止まり、そのまま引き寄せられる",
                "鉤縄は 2 以上の相手にだけ届き、呼び声は 0〜1 の相手にだけ届く。どちらの間合いにも罠があるので、同じ間合いで 2 ターン終えない。鉤爪は下がろうとするたびに 1 減るので、剥がす 1 ターンと下がる 1 ターンを続けて用意する。糸を緩めた次のフェーズは呼び声が来るので、そこで詰める。押しても引いても動かない（大きさ 2）。HP 90 で本体が前へ出る",
                "2 マス以上離れて 2 ターン居続けると、鉤縄と手繰り寄せを続ける",
                "鉤爪を 2 回外されると、糸を緩めて張り直す",
                "隣で 2 ターン粘ると、引きずり込みを続ける",
                "HP が半分を切ると、自分から淵を出て食い込む"),
            new EnemyJournalEntry(
                "distortion_root", "歪みの根", "2 以上",
                "捻じるの崩しと根を張る。根張りが乗ると根の横払いが +5",
                "根の横払いと根を張る。伸びる根で 1〜2 へ寄せられる",
                "棘と枯らしの息。棘は 3 以上だと +5、息を受けると回復が細る。状態を 2 つ付けると、樹皮を置いて振り払う",
                "根を張るは 0〜1 に、枯らしの息は 2 以上にだけ届く。どの間合いにも罠があるので、同じマスで 2 ターン終えない。攻撃だけで 4 枚続けても、移動を 2 ターン続けても咎められるので、2 ターンに 1 度動く。HP 133 で本体がせり上がって息がどこへでも届き、66 で根と息が同じフェーズに来る",
                "アタックを 4 回続けて受けると、根を張って足を止める",
                "Guard で 2 ターン受け切ると、崩しに回る",
                "スタンスを置くと、その構えを枯らしにくる",
                "状態を 2 つ付けられると、身を固めて振り払う",
                "2 ターン続けて動くと、先回りする",
                "HP が 3 分の 2 を切ると、せり上がって力を枯らす",
                "HP が 3 分の 1 を切ると、根と息を同じフェーズで使う"),
            new EnemyJournalEntry(
                "dragon_god", "竜王", "1〜2",
                "首の内側で、竜牙も首を伸ばすも届かない。代わりに踏みしだくが来て、崩しが付く。Guard が 0 だと +5。懐に 2 ターン居ると、翼で 2 マス打ち払われる",
                "竜牙と首を伸ばすが続けて来る。HP 166 から竜の息が来る。息は懐の外の全てのマスに届き、受けると次のターンは Guard が半分になる",
                "首を伸ばす。3 マス以上空けると +5。咆哮を受けると、次のターンは前へ出られない",
                "首は懐に届かない。息の予兆が見えたら懐へ入る。咆哮も息も 1 フェーズおきにしか来ないので、来ないフェーズに削る。Guard を固め続けると息が先に来る。HP 83 から本体が 1 マス前へ出て、懐に入っても翼で追い出され、咆哮で戻れなくなる。そのあとの息は灼けの切れたフェーズに来るので、Guard を積んで受ける。押しても引いても動かない（大きさ 3）",
                "懐に 2 ターン居続けると、翼で打ち払う",
                "Guard を 9 以上で 2 ターン受け続けると、息を先に吐く",
                "HP が 3 分の 2 を切ると、息を吐く",
                "HP が 3 分の 1 を切ると、降り立って懐から追い出す"),
        };

        private static readonly Dictionary<string, EnemyJournalEntry> ById = All.ToDictionary(e => e.Id, StringComparer.Ordinal);

        /// <summary>The entry for this roster id, or null when the roster gives it no 手記.</summary>
        public static EnemyJournalEntry Find(string enemyId) =>
            enemyId != null && ById.TryGetValue(enemyId, out EnemyJournalEntry entry) ? entry : null;

        /// <summary>The entry for this roster id. Throws for an id the roster gives no 手記.</summary>
        public static EnemyJournalEntry Of(string enemyId) =>
            Find(enemyId) ?? throw new ArgumentException($"the roster gives {enemyId} no 手記", nameof(enemyId));

        /// <summary>
        /// The enemy's page at this 開示度 (0〜2; a level outside is clamped): the three range rows from
        /// 1, the favoured range, the weakness and a boss's adaptation conditions from 2. Rows the level
        /// does not reach read 「？」.
        /// </summary>
        public static JournalPage Page(string enemyId, int disclosure, IReadOnlyList<MemoNote> memos = null, JournalContext context = JournalContext.Exploration)
        {
            EnemyJournalEntry entry = Of(enemyId);
            var rows = new List<JournalRow>
            {
                new JournalRow(GapZeroLabel, entry.AtGapZero, MovesDisclosure),
                new JournalRow(GapOneToTwoLabel, entry.AtGapOneToTwo, MovesDisclosure),
                new JournalRow(GapThreePlusLabel, entry.AtGapThreePlus, MovesDisclosure),
                new JournalRow(FavouredGapLabel, entry.FavouredGap, WeaknessDisclosure),
                new JournalRow(WeaknessLabel, entry.Weakness, WeaknessDisclosure),
            };
            for (int i = 0; i < entry.Adaptations.Count; i++)
                rows.Add(new JournalRow($"{AdaptationLabel} {i + 1}", entry.Adaptations[i], WeaknessDisclosure));
            string notes = string.Join("\n", (memos ?? Array.Empty<MemoNote>()).Where(n => !string.IsNullOrWhiteSpace(n.Text)).Select(n => n.Text));
            if (notes.Length > 0) rows.Add(new JournalRow(MemoLabel, context == JournalContext.Battle ? notes + "\n" + MemoLocked : notes));
            return new JournalPage(PageId(entry.Id), JournalTab.Enemy, entry.Name, rows, Clamp(disclosure));
        }

        /// <summary>
        /// The tendency line a combat node adds at 開示度 2 (dungeon_exploration_v4.md §6.3), or "" below
        /// 2 and for an id the roster gives no 手記.
        /// </summary>
        public static string Tendency(string enemyId, int disclosure)
        {
            EnemyJournalEntry entry = Find(enemyId);
            if (entry == null || Clamp(disclosure) < WeaknessDisclosure) return "";
            return $"傾向: {entry.Name}は{FavouredGapLabel} {entry.FavouredGap}";
        }

        public static int Clamp(int disclosure) => Math.Max(0, Math.Min(JournalPage.MaxDisclosure, disclosure));
    }
}
