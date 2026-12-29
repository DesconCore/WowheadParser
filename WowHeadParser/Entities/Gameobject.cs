/*
 * * Created by Traesh for AshamaneProject (https://github.com/AshamaneProject)
 */
using Newtonsoft.Json;
using Sql;
using System;
using System.Collections.Generic;
using static WowHeadParser.MainWindow;

namespace WowHeadParser.Entities
{
    class Gameobject : Entity
    {
        struct GameObjectParsing
        {
            public int id;
            public string name;
        }

        public class GameObjectLootParsing
        {
            public int id;
            public int count;
            public int outof;
            public dynamic modes;
            public int[] stack;

            public string percent;
            public string questRequired;
        }

        public class GameObjectLootItemParsing : GameObjectLootParsing
        {
            public int classs;
        }

        public class GameObjectQuestParsing
        {
            public int id;
        }

        public class GameObjectLootCurrencyParsing : GameObjectLootParsing
        {
            public int category;
            public string icon;
        }

        public Gameobject()
        {
            m_data.id = 0;
        }

        public Gameobject(int id)
        {
            m_data.id = id;
        }

        public override String GetWowheadUrl()
        {
            return GetWowheadBaseUrl() + "/object=" + m_data.id;
        }

        public override List<Entity> GetIdsFromZone(String zoneId, String zoneHtml)
        {
            String gameobjectJSon = Tools.ExtractListviewData(zoneHtml, "objects");

            List<Entity> tempArray = new List<Entity>();
            if (gameobjectJSon != null)
            {
                List<GameObjectParsing> parsingArray = JsonConvert.DeserializeObject<List<GameObjectParsing>>(gameobjectJSon);
                foreach (GameObjectParsing gameobjectTemplateStruct in parsingArray)
                {
                    Gameobject gameobject = new Gameobject(gameobjectTemplateStruct.id);
                    tempArray.Add(gameobject);
                }
            }


            return tempArray;
        }

        public override bool ParseSingleJson(int id = 0)
        {
            if (m_data.id == 0 && id == 0)
                return false;
            else if (m_data.id == 0 && id != 0)
                m_data.id = id;

            bool optionSelected = false;
            String gameobjectHtml = Tools.GetHtmlFromWowhead(GetWowheadUrl());

            if (String.IsNullOrWhiteSpace(gameobjectHtml) || Tools.IsFetchBlocked(gameobjectHtml) || Tools.IsNotFoundPage(gameobjectHtml))
                return FailParse(Tools.DescribeFetchFailure(GetWowheadUrl()));

            // Tooltip/XML fallback has name only, no listviews:
            // remember it so empty loot options can say so (and
            // point at pages\object-<id>.html) instead of claiming
            // the object has no loot list.
            m_fromFallbackFormat = Tools.IsFallbackFormatPage(gameobjectHtml);

            bool entityFound = Tools.HasEntityLink(gameobjectHtml, "object", m_data.id);
            String gameobjectDataJSon = Tools.ExtractEntityData(gameobjectHtml, "g_objects", m_data.id);
            if (gameobjectDataJSon != null)
            {
                int requestedId = m_data.id;
                m_data = JsonConvert.DeserializeObject<GameObjectParsing>(gameobjectDataJSon);
                if (m_data.id == 0)
                    m_data.id = requestedId;
                entityFound = true;
            }

            if (IsCheckboxChecked("locale") || IsCheckboxChecked("template"))
                optionSelected = true;

            if (IsCheckboxChecked("loot"))
            {
                // The loot listview id depends on the object kind:
                // chests use "contains", mineral veins (Mithril
                // Deposit 2040) use "mining" and herbs use
                // "herbalism". Loot must accept all three, or a
                // vein parsed with only "loot" marked comes back
                // with "no contains list found" and no SQL.
                String gameobjectLootItemJSon = Tools.ExtractListviewData(gameobjectHtml, "contains");
                m_lootSource = "contains";
                if (gameobjectLootItemJSon == null)
                {
                    gameobjectLootItemJSon = Tools.ExtractListviewData(gameobjectHtml, "mining");
                    m_lootSource = "mining";
                }
                if (gameobjectLootItemJSon == null)
                {
                    gameobjectLootItemJSon = Tools.ExtractListviewData(gameobjectHtml, "herbalism");
                    m_lootSource = "herbalism";
                }
                String gameobjectLootCurrencyJSon = m_lootSource == "contains"
                    ? Tools.ExtractListviewData(gameobjectHtml, "contains-currency")
                    : null;
                if (gameobjectLootItemJSon != null || gameobjectLootCurrencyJSon != null)
                {
                    GameObjectLootItemParsing[] gameobjectLootItemDatas = gameobjectLootItemJSon != null ? JsonConvert.DeserializeObject<GameObjectLootItemParsing[]>(gameobjectLootItemJSon) : new GameObjectLootItemParsing[0];
                    GameObjectLootCurrencyParsing[] gameobjectLootCurrencyDatas = gameobjectLootCurrencyJSon != null ? JsonConvert.DeserializeObject<GameObjectLootCurrencyParsing[]>(gameobjectLootCurrencyJSon) : new GameObjectLootCurrencyParsing[0];
                    SetGameobjectLootData(gameobjectLootItemDatas, gameobjectLootCurrencyDatas,
                        Tools.ExtractListviewTotalCount(gameobjectHtml, m_lootSource));
                    optionSelected = true;
                }
                else
                    m_lootSource = "";
            }

            if (IsCheckboxChecked("herbalism"))
            {
                String gameobjectHerbalismJSon = Tools.ExtractListviewData(gameobjectHtml, "herbalism");
                m_herbalismSource = "herbalism";
                if (gameobjectHerbalismJSon == null)
                {
                    gameobjectHerbalismJSon = Tools.ExtractListviewData(gameobjectHtml, "contains");
                    m_herbalismSource = "contains";
                }
                if (gameobjectHerbalismJSon != null)
                {
                    GameObjectLootParsing[] gameobjectHerbalismDatas = JsonConvert.DeserializeObject<GameObjectLootParsing[]>(gameobjectHerbalismJSon);
                    SetGameobjectHerbalismOrMiningData(gameobjectHerbalismDatas, Tools.ExtractListviewTotalCount(gameobjectHtml, m_herbalismSource), true);
                    optionSelected = true;
                }
                else
                    m_herbalismSource = "";
            }

            if (IsCheckboxChecked("mining"))
            {
                String gameobjectMiningJSon = Tools.ExtractListviewData(gameobjectHtml, "mining");
                m_miningSource = "mining";
                if (gameobjectMiningJSon == null)
                {
                    gameobjectMiningJSon = Tools.ExtractListviewData(gameobjectHtml, "contains");
                    m_miningSource = "contains";
                }
                if (gameobjectMiningJSon != null)
                {
                    GameObjectLootParsing[] gameobjectMiningDatas = JsonConvert.DeserializeObject<GameObjectLootParsing[]>(gameobjectMiningJSon);
                    SetGameobjectHerbalismOrMiningData(gameobjectMiningDatas, Tools.ExtractListviewTotalCount(gameobjectHtml, m_miningSource), false);
                    optionSelected = true;
                }
                else
                    m_miningSource = "";
            }

            if (IsCheckboxChecked("quest starter"))
            {
                String questStarterJson = Tools.ExtractListviewData(gameobjectHtml, "starts")
                    ?? Tools.ExtractListviewData(gameobjectHtml, "starts-quests")
                    ?? Tools.ExtractListviewData(gameobjectHtml, "started-by");
                if (questStarterJson != null)
                {
                    m_gameobjectQuestStarterDatas =
                        JsonConvert.DeserializeObject<GameObjectQuestParsing[]>(questStarterJson);
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("quest ender"))
            {
                String questEnderJson = Tools.ExtractListviewData(gameobjectHtml, "ends")
                    ?? Tools.ExtractListviewData(gameobjectHtml, "ends-quests")
                    ?? Tools.ExtractListviewData(gameobjectHtml, "ended-by");
                if (questEnderJson != null)
                {
                    m_gameobjectQuestEnderDatas =
                        JsonConvert.DeserializeObject<GameObjectQuestParsing[]>(questEnderJson);
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("objective of"))
            {
                String objectiveJson = Tools.ExtractListviewData(gameobjectHtml, "objective-of-quest")
                    ?? Tools.ExtractListviewData(gameobjectHtml, "objective-of")
                    ?? Tools.ExtractListviewData(gameobjectHtml, "objectives-of-quest");
                if (objectiveJson != null)
                {
                    m_gameobjectObjectiveOfDatas =
                        JsonConvert.DeserializeObject<GameObjectQuestParsing[]>(objectiveJson);
                    optionSelected = true;
                }
            }

            if (optionSelected || entityFound)
                return true;
            return FailParse("unexpected Wowhead page format: " + GetWowheadUrl());
        }

        public void SetGameobjectLootData(GameObjectLootItemParsing[] gameobjectLootItemDatas, GameObjectLootCurrencyParsing[] gameobjectLootCurrencyDatas, int totalCount = 0)
        {
            GameObjectLootParsing[] gameobjectLootDatas = new GameObjectLootParsing[gameobjectLootItemDatas.Length + gameobjectLootCurrencyDatas.Length];
            Array.Copy(gameobjectLootItemDatas, gameobjectLootDatas, gameobjectLootItemDatas.Length);
            Array.Copy(gameobjectLootCurrencyDatas, 0, gameobjectLootDatas, gameobjectLootItemDatas.Length, gameobjectLootCurrencyDatas.Length);

            List<String> modes = new List<String>() { "1", "2", "4", "33554432" };

            for (uint i = 0; i < gameobjectLootDatas.Length; ++i)
            {
                float count = 0.0f;
                float outof = 0.0f;
                float percent = 0.0f;

                if (gameobjectLootDatas[i].outof > 0)
                {
                    percent = (float)gameobjectLootDatas[i].count * 100 / (float)gameobjectLootDatas[i].outof;
                }
                else if (totalCount > 0 && totalCount >= gameobjectLootDatas[i].count)
                {
                    // Mining/herbalism rows can carry count only;
                    // the listview _totalCount is how many times
                    // the vein/herb was gathered (the denominator).
                    percent = (float)gameobjectLootDatas[i].count * 100 / (float)totalCount;
                }
                else foreach (String mode in modes)
                {
                    try
                    {
                        count = (float)Convert.ToDouble(gameobjectLootDatas[i].modes[mode]["count"]);
                        outof = (float)Convert.ToDouble(gameobjectLootDatas[i].modes[mode]["outof"]);
                        percent = count * 100 / outof;
                    }
                    catch (Exception) { }
                }

                GameObjectLootItemParsing currentItemParsing = null;
                try
                {
                    currentItemParsing = (GameObjectLootItemParsing)gameobjectLootDatas[i];
                }
                catch (Exception) { }

                gameobjectLootDatas[i].questRequired = currentItemParsing != null && currentItemParsing.classs == 12 ? "1": "0";

                // Normalize
                if (percent > 99.0f)
                    percent = 100.0f;

                gameobjectLootDatas[i].percent = Tools.NormalizeFloat(percent);
            }

            m_gameobjectLootDatas = gameobjectLootDatas;
        }

        public void SetGameobjectHerbalismOrMiningData(GameObjectLootParsing[] gameobjectHerbalismOrMiningDatas, int totalCount, bool herbalism)
        {
            for (uint i = 0; i < gameobjectHerbalismOrMiningDatas.Length; ++i)
            {
                int outof = gameobjectHerbalismOrMiningDatas[i].outof > 0 ? gameobjectHerbalismOrMiningDatas[i].outof
                    : (totalCount >= gameobjectHerbalismOrMiningDatas[i].count ? totalCount : 0);
                float percent = outof > 0 ? (float)gameobjectHerbalismOrMiningDatas[i].count * 100 / (float)outof : 0;

                gameobjectHerbalismOrMiningDatas[i].percent = Tools.NormalizeFloat(percent);
            }

            if (herbalism)
                m_gameobjectHerbalismDatas = gameobjectHerbalismOrMiningDatas;
            else
                m_gameobjectMiningDatas = gameobjectHerbalismOrMiningDatas;
        }

        public override String GetSQLRequest()
        {
            String returnSql = "";

            if (m_data.id == 0 || isError)
                return returnSql;

            if (IsCheckboxChecked("template"))
            {
                if (!String.IsNullOrEmpty(m_data.name))
                {
                    SqlBuilder templateBuilder = new SqlBuilder("gameobject_template", "entry", SqlQueryType.InsertOrUpdate);
                    templateBuilder.SetFieldsNames("name");
                    templateBuilder.AppendFieldsValue(m_data.id, m_data.name);
                    returnSql += templateBuilder.ToString() + "\n";
                }
                else
                    returnSql += "-- Template skipped: object name not found on the Wowhead page.\n";
            }

            if (IsCheckboxChecked("locale"))
            {
                LocaleConstant localeIndex = (LocaleConstant)Properties.Settings.Default.localIndex;

                if (localeIndex != 0)
                {
                    m_gameobjectLocalesBuilder = new SqlBuilder("gameobject_template_locale", "entry");
                    m_gameobjectLocalesBuilder.SetFieldsNames("locale", "name");

                    m_gameobjectLocalesBuilder.AppendFieldsValue(m_data.id, localeIndex.ToString(), m_data.name);
                    returnSql += m_gameobjectLocalesBuilder.ToString() + "\n";
                }
                else
                {
                    m_gameobjectLocalesBuilder = new SqlBuilder("gameobject_template", "entry");
                    m_gameobjectLocalesBuilder.SetFieldsNames("name");

                    m_gameobjectLocalesBuilder.AppendFieldsValue(m_data.id, m_data.name);
                    returnSql += m_gameobjectLocalesBuilder.ToString() + "\n";
                }
            }

            // Loot/mining/herbalism can all resolve to the same
            // listview (a vein has only "mining"); generate that
            // list once instead of repeating the same SQL block
            // for every marked option.
            List<String> generatedSources = new List<String>();

            if (IsCheckboxChecked("loot") && m_gameobjectLootDatas != null
                && m_gameobjectLootDatas.Length > 0)
            {
                generatedSources.Add(m_lootSource);
                m_gameobjectLootBuilder = new SqlBuilder("gameobject_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                m_gameobjectLootBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                returnSql += "UPDATE gameobject_template SET data1 = " + m_data.id + " WHERE entry = " + m_data.id + " AND type IN (3, 50);\n";
                foreach (GameObjectLootParsing gameobjectLootData in m_gameobjectLootDatas)
                {
                    GameObjectLootCurrencyParsing currentLootCurrencyData = null;
                    try
                    {
                        currentLootCurrencyData = (GameObjectLootCurrencyParsing)gameobjectLootData;
                    }
                    catch (Exception ex) { }

                    int idMultiplier = currentLootCurrencyData != null ? -1 : 1;

                    if (idMultiplier < 1)
                        continue;

                    int minLootCount = gameobjectLootData.stack != null && gameobjectLootData.stack.Length >= 1 ? gameobjectLootData.stack[0] : 1;
                    int maxLootCount = gameobjectLootData.stack != null && gameobjectLootData.stack.Length >= 2 ? gameobjectLootData.stack[1] : minLootCount;


                    m_gameobjectLootBuilder.AppendFieldsValue(  m_data.id, // Entry
                                                                gameobjectLootData.id * idMultiplier, // Item
                                                                0, // Reference
                                                                gameobjectLootData.percent, // Chance
                                                                gameobjectLootData.questRequired, // QuestRequired
                                                                1, // LootMode
                                                                0, // GroupId
                                                                minLootCount, // MinCount
                                                                maxLootCount, // MaxCount
                                                                ""); // Comment
                }

                returnSql += m_gameobjectLootBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("herbalism") && m_gameobjectHerbalismDatas != null
                && m_gameobjectHerbalismDatas.Length > 0
                && generatedSources.Contains(m_herbalismSource))
                returnSql += "-- Herbalism: same \"" + m_herbalismSource + "\" list as loot above, not repeated.\n";
            else if (IsCheckboxChecked("herbalism") && m_gameobjectHerbalismDatas != null
                && m_gameobjectHerbalismDatas.Length > 0)
            {
                generatedSources.Add(m_herbalismSource);
                m_gameobjectHerbalismBuilder = new SqlBuilder("gameobject_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                m_gameobjectHerbalismBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                returnSql += "UPDATE gameobject_template SET data1 = " + m_data.id + " WHERE entry = " + m_data.id + " AND type IN (3, 50);\n";
                foreach (GameObjectLootParsing gameobjectHerbalismData in m_gameobjectHerbalismDatas)
                    m_gameobjectHerbalismBuilder.AppendFieldsValue(m_data.id, // Entry
                                                                   gameobjectHerbalismData.id, // Item
                                                                   0, // Reference
                                                                   gameobjectHerbalismData.percent, // Chance
                                                                   0, // QuestRequired
                                                                   1, // LootMode
                                                                   0, // GroupId
                                                                   gameobjectHerbalismData.stack != null && gameobjectHerbalismData.stack.Length >= 1 ? gameobjectHerbalismData.stack[0] : 1, // MinCount
                                                                   gameobjectHerbalismData.stack != null && gameobjectHerbalismData.stack.Length >= 2 ? gameobjectHerbalismData.stack[1] : 1, // MaxCount
                                                                   ""); // Comment

                returnSql += m_gameobjectHerbalismBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("mining") && m_gameobjectMiningDatas != null
                && m_gameobjectMiningDatas.Length > 0
                && generatedSources.Contains(m_miningSource))
                returnSql += "-- Mining: same \"" + m_miningSource + "\" list as above, not repeated.\n";
            else if (IsCheckboxChecked("mining") && m_gameobjectMiningDatas != null
                && m_gameobjectMiningDatas.Length > 0)
            {
                generatedSources.Add(m_miningSource);
                m_gameobjectMiningBuilder = new SqlBuilder("gameobject_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                m_gameobjectMiningBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                returnSql += "UPDATE gameobject_template SET data1 = " + m_data.id + " WHERE entry = " + m_data.id + " AND type IN (3, 50);\n";
                foreach (GameObjectLootParsing gameobjectMiningData in m_gameobjectMiningDatas)
                    m_gameobjectMiningBuilder.AppendFieldsValue(m_data.id, // Entry
                                                                gameobjectMiningData.id, // Item
                                                                0, // Reference
                                                                gameobjectMiningData.percent, // Chance
                                                                0, // QuestRequired
                                                                1, // LootMode
                                                                0, // GroupId
                                                                gameobjectMiningData.stack != null && gameobjectMiningData.stack.Length >= 1 ? gameobjectMiningData.stack[0] : 1, // MinCount
                                                                gameobjectMiningData.stack != null && gameobjectMiningData.stack.Length >= 2 ? gameobjectMiningData.stack[1] : 1, // MaxCount
                                                                ""); // Comment

                returnSql += m_gameobjectMiningBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("quest starter") && m_gameobjectQuestStarterDatas != null
                && m_gameobjectQuestStarterDatas.Length > 0)
            {
                SqlBuilder questStarterBuilder = new SqlBuilder("gameobject_queststarter", "id", SqlQueryType.DeleteInsertByPair);
                questStarterBuilder.SetFieldsNames("quest");
                foreach (GameObjectQuestParsing questData in m_gameobjectQuestStarterDatas)
                    questStarterBuilder.AppendFieldsValue(m_data.id, questData.id);
                returnSql += questStarterBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("quest ender") && m_gameobjectQuestEnderDatas != null
                && m_gameobjectQuestEnderDatas.Length > 0)
            {
                SqlBuilder questEnderBuilder = new SqlBuilder("gameobject_questender", "id", SqlQueryType.DeleteInsertByPair);
                questEnderBuilder.SetFieldsNames("quest");
                foreach (GameObjectQuestParsing questData in m_gameobjectQuestEnderDatas)
                    questEnderBuilder.AppendFieldsValue(m_data.id, questData.id);
                returnSql += questEnderBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("objective of") && m_gameobjectObjectiveOfDatas != null
                && m_gameobjectObjectiveOfDatas.Length > 0)
            {
                // Gameobject objectives are negative in AzerothCore.
                returnSql += "-- Objective of: fills RequiredNpcOrGo1 (negative = gameobject) only where empty; check the count by hand.\n";
                foreach (GameObjectQuestParsing questData in m_gameobjectObjectiveOfDatas)
                    returnSql += "UPDATE quest_template SET RequiredNpcOrGo1 = -" + m_data.id
                        + ", RequiredNpcOrGoCount1 = 1 WHERE ID = " + questData.id
                        + " AND RequiredNpcOrGo1 = 0;\n";
            }
            if (IsCheckboxChecked("objective of") && (m_gameobjectObjectiveOfDatas == null || m_gameobjectObjectiveOfDatas.Length == 0))
                returnSql += "-- Objective of: object " + m_data.id + " is no quest objective on the Wowhead page.\n";
            if (IsCheckboxChecked("quest starter") && (m_gameobjectQuestStarterDatas == null || m_gameobjectQuestStarterDatas.Length == 0))
                returnSql += "-- Quest starter: object " + m_data.id + " starts no quest on the Wowhead page.\n";
            if (IsCheckboxChecked("quest ender") && (m_gameobjectQuestEnderDatas == null || m_gameobjectQuestEnderDatas.Length == 0))
                returnSql += "-- Quest ender: object " + m_data.id + " ends no quest on the Wowhead page.\n";

            // Empty option: say why. With the tooltip fallback
            // there are no listviews at all, so the fix is the
            // saved full page, not another option.
            String fallbackNote = m_fromFallbackFormat
                ? " skipped: Wowhead full page could not be read, only the tooltip format (no loot list)."
                    + (String.IsNullOrEmpty(Tools.LastFullPageDiagnostic)
                        ? ""
                        : " Headless browser: " + Tools.LastFullPageDiagnostic + ".")
                    + " Open the page in your browser, save it as pages\\object-" + m_data.id + ".html next to the exe, then parse again.\n"
                : null;
            if (IsCheckboxChecked("loot") && (m_gameobjectLootDatas == null || m_gameobjectLootDatas.Length == 0))
                returnSql += fallbackNote != null
                    ? "-- Loot" + fallbackNote
                    : "-- Loot: no contains/mining/herbalism list found on the Wowhead page for object " + m_data.id + ".\n";
            if (IsCheckboxChecked("herbalism") && (m_gameobjectHerbalismDatas == null || m_gameobjectHerbalismDatas.Length == 0))
                returnSql += fallbackNote != null
                    ? "-- Herbalism" + fallbackNote
                    : "-- Herbalism: no herbalism/contains list found on the Wowhead page for object " + m_data.id + ".\n";
            if (IsCheckboxChecked("mining") && (m_gameobjectMiningDatas == null || m_gameobjectMiningDatas.Length == 0))
                returnSql += fallbackNote != null
                    ? "-- Mining" + fallbackNote
                    : "-- Mining: no mining/contains list found on the Wowhead page for object " + m_data.id + ".\n";

            return returnSql;
        }

        private GameObjectParsing m_data;
        private bool m_fromFallbackFormat;
        private String m_lootSource = "";
        private String m_herbalismSource = "";
        private String m_miningSource = "";
        protected GameObjectLootParsing[] m_gameobjectLootDatas;
        protected GameObjectLootParsing[] m_gameobjectHerbalismDatas;
        protected GameObjectLootParsing[] m_gameobjectMiningDatas;
        protected GameObjectQuestParsing[] m_gameobjectQuestStarterDatas;
        protected GameObjectQuestParsing[] m_gameobjectQuestEnderDatas;
        protected GameObjectQuestParsing[] m_gameobjectObjectiveOfDatas;

        protected SqlBuilder m_gameobjectLootBuilder;
        protected SqlBuilder m_gameobjectHerbalismBuilder;
        protected SqlBuilder m_gameobjectMiningBuilder;
        protected SqlBuilder m_gameobjectLocalesBuilder;
    }
}
