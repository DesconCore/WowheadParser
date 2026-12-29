/*
 * * Created by Traesh for AshamaneProject (https://github.com/AshamaneProject)
 */
using Newtonsoft.Json;
using Sql;
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using static WowHeadParser.MainWindow;
using System.Windows.Forms;

namespace WowHeadParser.Entities
{
    enum reactOrder
    {
        ALLIANCE    = 0,
        HORDE       = 1
    }

    class CreatureTemplateParsing
    {
        public int id;
        public int classification;
        public int family;
        public int type;
        public bool boss;
        public int hasQuests;
        public int minlevel;
        public int maxlevel;
        public int[] location;
        public string name;
        public string tag; // subname
        public string[] react;
        public String health;

        public String minGold;
        public String maxGold;
        public float healthModifier;
    }

    class NpcVendorParsing
    {
        public int classs;
        public int flags2;
        public int id;
        public int level;
        public string name;
        public int slot;
        public int[] source;
        public int subclass;
        public int standing;
        public int avail;
        public int[] stack;
        public dynamic cost;

        public int integerCost;
        public int integerExtendedCost;
        public int incrTime;
    }

    class CreatureLootParsing
    {
        public int id;
        public dynamic modes;
        public int count;
        public int outof;
        public int[] stack;

        public string percent;
        public string questRequired;
        public string mode;
    }

    class CreatureLootItemParsing : CreatureLootParsing
    {
        public int classs;
        // No second "count" here: it hid CreatureLootParsing.count,
        // so the percent math read the base field (always 0) and
        // every drop came out with Chance 0.
        public int[] bonustrees;
    }

    class CreatureLootCurrencyParsing : CreatureLootParsing
    {
        public int category;
        public string icon;
    }

    class CreatureTrainerParsing
    {
        public int id;
        public int trainingcost;
        public int[] skill;
        public int learnedat;
        public int level;
    }

    class CreatureAbilityParsing
    {
        public int id;
    }

    class QuestStarterEnderParsing
    {
        public int category;
        public int category2;
        public int id;
        public int level;
        public int money;
        public string nam;
        public int reqlevel;
        public int side;
        public int xp;
    }

    class Creature : Entity
    {
        public Creature()
        {
            m_creatureTemplateData = new CreatureTemplateParsing();
            m_creatureTemplateData.id = 0;
        }

        public Creature(int id)
        {
            m_creatureTemplateData = new CreatureTemplateParsing();
            m_creatureTemplateData.id = id;
        }

        public override String GetWowheadUrl()
        {
            return GetWowheadBaseUrl() + "/npc=" + m_creatureTemplateData.id;
        }

        public override List<Entity> GetIdsFromZone(String zoneId, String zoneHtml)
        {
            String creatureJSon = Tools.ExtractListviewData(zoneHtml, "npcs");

            List<Entity> tempArray = new List<Entity>();
            if (creatureJSon != null)
            {
                List<CreatureTemplateParsing> parsingArray = JsonConvert.DeserializeObject<List<CreatureTemplateParsing>>(creatureJSon);
                foreach (CreatureTemplateParsing creatureTemplateStruct in parsingArray)
                {
                    Creature creature = new Creature(creatureTemplateStruct.id);
                    tempArray.Add(creature);
                }
            }

            return tempArray;
        }

        public override bool ParseSingleJson(int id = 0)
        {
            if (m_creatureTemplateData.id == 0 && id == 0)
                return false;
            else if (m_creatureTemplateData.id == 0 && id != 0)
                m_creatureTemplateData.id = id;

            bool optionSelected = false;
            String creatureHtml = Tools.GetHtmlFromWowhead(GetWowheadUrl(), webClient);
            m_fromFallbackFormat = Tools.IsFallbackFormatPage(creatureHtml);

            if (String.IsNullOrWhiteSpace(creatureHtml) || Tools.IsFetchBlocked(creatureHtml) || Tools.IsNotFoundPage(creatureHtml))
                return FailParse(Tools.DescribeFetchFailure(GetWowheadUrl()));

            bool entityFound = Tools.HasEntityLink(creatureHtml, "npc", m_creatureTemplateData.id);
            String creatureHealthPattern = @"<div>(?:Health|Vie): ((?:\d|,|\.)+)</div>";
            String creatureMoneyPattern = @"\[money=([0-9]+)\]";

            String creatureTemplateDataJSon = Tools.ExtractEntityData(creatureHtml, "g_npcs", m_creatureTemplateData.id);
            if (creatureTemplateDataJSon != null)
            {
                CreatureTemplateParsing creatureTemplateData = JsonConvert.DeserializeObject<CreatureTemplateParsing>(creatureTemplateDataJSon);
                if (creatureTemplateData.id == 0)
                    creatureTemplateData.id = m_creatureTemplateData.id;
                entityFound = true;

                String creatureHealthDataJSon = Tools.ExtractJsonFromWithPattern(creatureHtml, creatureHealthPattern);
                String creatureMoneyData = Tools.ExtractJsonFromWithPattern(creatureHtml, creatureMoneyPattern);
                SetCreatureTemplateData(creatureTemplateData, creatureMoneyData, creatureHealthDataJSon);

                // Without m_creatureTemplateData we can't really do anything, so return false
                if (m_creatureTemplateData == null)
                    return false;
            }

            if (IsCheckboxChecked("locale"))
                optionSelected = true;

            if (IsCheckboxChecked("template"))
            {
                String modelPattern = @"WH.Wow.ModelViewer.showLightbox\(\{\&quot;type\&quot;:1,&quot;typeId\&quot;:" + m_creatureTemplateData.id + @",\&quot;displayId\&quot;:([0-9]+)\}\)";

                String modelId = Tools.ExtractJsonFromWithPattern(creatureHtml, modelPattern);
                m_modelid = modelId != null ? Int32.Parse(modelId) : 0;
                optionSelected = true;
            }

            if (IsCheckboxChecked("vendor"))
            {
                String npcVendorJSon = Tools.ExtractListviewData(creatureHtml, "sells");
                if (npcVendorJSon != null)
                {
                    NpcVendorParsing[] npcVendorDatas = JsonConvert.DeserializeObject<NpcVendorParsing[]>(npcVendorJSon);
                    SetNpcVendorData(npcVendorDatas);
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("loot"))
            {
                String creatureLootJSon = Tools.ExtractListviewData(creatureHtml, "drops");
                String creatureLootCurrencyJSon = Tools.ExtractListviewData(creatureHtml, "drop-currency")
                    ?? Tools.ExtractListviewData(creatureHtml, "drops-currency");
                if (creatureLootJSon != null || creatureLootCurrencyJSon != null)
                {
                    CreatureLootItemParsing[] creatureLootDatas = creatureLootJSon != null ? JsonConvert.DeserializeObject<CreatureLootItemParsing[]>(creatureLootJSon) : new CreatureLootItemParsing[0];
                    CreatureLootCurrencyParsing[] creatureLootCurrencyDatas = creatureLootCurrencyJSon != null ? JsonConvert.DeserializeObject<CreatureLootCurrencyParsing[]>(creatureLootCurrencyJSon) : new CreatureLootCurrencyParsing[0];

                    SetCreatureLootData(creatureLootDatas, creatureLootCurrencyDatas,
                        Tools.ExtractListviewTotalCount(creatureHtml, "drops"));
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("skinning"))
            {
                String creatureSkinningJSon = Tools.ExtractListviewData(creatureHtml, "skinning");
                if (creatureSkinningJSon != null)
                {
                    CreatureLootItemParsing[] creatureLootDatas = JsonConvert.DeserializeObject<CreatureLootItemParsing[]>(creatureSkinningJSon);
                    SetCreatureSkinningData(creatureLootDatas, Tools.ExtractListviewTotalCount(creatureHtml, "skinning"));
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("pickpocketing"))
            {
                String creaturePickpocketJSon = Tools.ExtractListviewData(creatureHtml, "pickpocketing");
                if (creaturePickpocketJSon != null)
                {
                    CreatureLootItemParsing[] creatureLootDatas = JsonConvert.DeserializeObject<CreatureLootItemParsing[]>(creaturePickpocketJSon);
                    SetCreaturePickpocketData(creatureLootDatas, Tools.ExtractListviewTotalCount(creatureHtml, "pickpocketing"));
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("trainer"))
            {
                String creatureTrainerJSon = Tools.ExtractListviewData(creatureHtml, "teaches")
                    ?? Tools.ExtractListviewData(creatureHtml, "teaches-recipe")
                    ?? Tools.ExtractListviewData(creatureHtml, "teaches-ability");
                if (creatureTrainerJSon != null)
                {
                    CreatureTrainerParsing[] creatureTrainerDatas = JsonConvert.DeserializeObject<CreatureTrainerParsing[]>(creatureTrainerJSon);
                    m_creatureTrainerDatas = creatureTrainerDatas;
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("quest starter"))
            {
                String creatureQuestStarterJSon = Tools.ExtractListviewData(creatureHtml, "starts") ?? Tools.ExtractListviewData(creatureHtml, "starts-quests") ?? Tools.ExtractListviewData(creatureHtml, "started-by");
                if (creatureQuestStarterJSon != null)
                {
                    QuestStarterEnderParsing[] creatureQuestStarterDatas = JsonConvert.DeserializeObject<QuestStarterEnderParsing[]>(creatureQuestStarterJSon);
                    m_creatureQuestStarterDatas = creatureQuestStarterDatas;
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("quest ender"))
            {
                String creatureQuestEnderJSon = Tools.ExtractListviewData(creatureHtml, "ends") ?? Tools.ExtractListviewData(creatureHtml, "ends-quests") ?? Tools.ExtractListviewData(creatureHtml, "ended-by");
                if (creatureQuestEnderJSon != null)
                {
                    QuestStarterEnderParsing[] creatureQuestEnderDatas = JsonConvert.DeserializeObject<QuestStarterEnderParsing[]>(creatureQuestEnderJSon);
                    m_creatureQuestEnderDatas = creatureQuestEnderDatas;
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("abilities"))
            {
                String creatureAbilitiesJSon = Tools.ExtractListviewData(creatureHtml, "abilities")
                    ?? Tools.ExtractListviewData(creatureHtml, "spells");
                if (creatureAbilitiesJSon != null)
                {
                    m_creatureAbilityDatas =
                        JsonConvert.DeserializeObject<CreatureAbilityParsing[]>(creatureAbilitiesJSon);
                    optionSelected = true;
                }
            }

            if (optionSelected || entityFound)
                return true;
            return FailParse("unexpected Wowhead page format: " + GetWowheadUrl());
        }

        public void SetCreatureTemplateData(CreatureTemplateParsing creatureData, String money, String creatureHealthDataJSon)
        {
            m_creatureTemplateData = creatureData;

            m_isBoss = false;
            m_faction = GetFactionFromReact();

            if (m_creatureTemplateData.minlevel == 9999 || m_creatureTemplateData.maxlevel == 9999)
            {
                m_isBoss = true;
                // WotLK boss ("??") templates use level 83.
                m_creatureTemplateData.minlevel = 83;
                m_creatureTemplateData.maxlevel = 83;
            }

            m_subname = m_creatureTemplateData.tag ?? "";

            m_creatureTemplateData.minGold = "0";
            m_creatureTemplateData.maxGold = "0";

            decimal averageMoney = 0;
            if (Decimal.TryParse(money, out averageMoney))
            {
                int roundNumber = Math.Min((int)Math.Pow(10.0, (double)(money.Length - 1)), 10000);

                m_creatureTemplateData.minGold = (((int)Math.Floor(averageMoney / roundNumber)) * roundNumber).ToString();
                m_creatureTemplateData.maxGold = (((int)Math.Ceiling(averageMoney / roundNumber)) * roundNumber).ToString();
            }

            if (creatureHealthDataJSon != null)
                m_creatureTemplateData.health = creatureHealthDataJSon.Replace(",", "");
        }

        public void SetNpcVendorData(NpcVendorParsing[] npcVendorDatas)
        {
            for (uint i = 0; i < npcVendorDatas.Length; ++i)
            {
                npcVendorDatas[i].avail = npcVendorDatas[i].avail == -1 ? 0 : npcVendorDatas[i].avail;
                npcVendorDatas[i].incrTime = npcVendorDatas[i].avail != 0 ? 3600 : 0;

                try
                {
                    int cost = Convert.ToInt32(npcVendorDatas[i].cost[0]);
                    npcVendorDatas[i].integerCost = cost;

                    List<Int32> itemId          = new List<Int32>();
                    List<Int32> itemCount       = new List<Int32>();

                    List<Int32> currencyId      = new List<Int32>();
                    List<Int32> currencyCount   = new List<Int32>();

                    foreach (JArray itemCost in npcVendorDatas[i].cost[2])
                    {
                        itemId.Add(Convert.ToInt32(itemCost[0]));
                        itemCount.Add(Convert.ToInt32(itemCost[1]));
                    }

                    foreach (JArray currencyCost in npcVendorDatas[i].cost[1])
                    {
                        currencyId.Add(Convert.ToInt32(currencyCost[0]));
                        currencyCount.Add(Convert.ToInt32(currencyCost[1]));
                    }

                    // Emblem/item costs need an ItemExtendedCost id
                    // the page does not give; -1 = skip this row
                    // instead of inserting it for free.
                    npcVendorDatas[i].integerExtendedCost =
                        (itemId.Count > 0 || currencyId.Count > 0) ? -1 : 0;
                }
                catch (Exception ex)
                {
                    npcVendorDatas[i].integerCost = 0;
                    npcVendorDatas[i].integerExtendedCost = 0;
                }
            }

            m_npcVendorDatas = npcVendorDatas;
        }

        public void SetCreatureLootData(CreatureLootItemParsing[] creatureLootItemDatas, CreatureLootCurrencyParsing[] creatureLootCurrencyDatas, int totalCount = 0)
        {
            List<CreatureLootParsing> lootsData = new List<CreatureLootParsing>();

            CreatureLootParsing[] allLootData = new CreatureLootParsing[creatureLootItemDatas.Length + creatureLootCurrencyDatas.Length];
            Array.Copy(creatureLootItemDatas, allLootData, creatureLootItemDatas.Length);
            Array.Copy(creatureLootCurrencyDatas, 0, allLootData, creatureLootItemDatas.Length, creatureLootCurrencyDatas.Length);

            for (uint i = 0; i < allLootData.Length; ++i)
            {
                float percent = 0.0f;
                String currentMode = "0";
                bool percentKnown = false;

                // WotLK rows carry count/outof directly. Rows without
                // their own outof fall back to the listview total.
                int outof = allLootData[i].outof > 0 ? allLootData[i].outof : totalCount;
                if (outof > 0 && allLootData[i].count >= 0)
                {
                    percent = (float)allLootData[i].count * 100 / (float)outof;
                    percentKnown = true;
                }
                else if (allLootData[i].modes != null)
                {
                    // Retail-style rows: chances live per difficulty
                    // mode. Try the row's own mode first, then the
                    // plain "0" mode, then any mode with data. Rows
                    // must not be dropped just because modes is
                    // missing or shaped differently.
                    List<String> modeKeys = new List<String>();
                    try
                    {
                        String realItemMode = Convert.ToString(allLootData[i].modes["mode"]);
                        if (!String.IsNullOrEmpty(realItemMode))
                        {
                            currentMode = realItemMode;
                            modeKeys.Add(realItemMode);
                            if (realItemMode == "24")
                                modeKeys.Add("8");
                            if (realItemMode == "33554433" || realItemMode == "33554434")
                                modeKeys.Add("4");
                        }
                    }
                    catch (Exception) { }
                    modeKeys.Add("0");
                    modeKeys.Add("4");
                    modeKeys.Add("8");
                    modeKeys.Add("16");
                    modeKeys.Add("32");
                    modeKeys.Add("64");

                    foreach (String modeKey in modeKeys)
                    {
                        try
                        {
                            float count = (float)Convert.ToDouble(allLootData[i].modes[modeKey]["count"]);
                            float modeOutof = (float)Convert.ToDouble(allLootData[i].modes[modeKey]["outof"]);
                            if (modeOutof > 0 && count >= 0)
                            {
                                percent = count * 100 / modeOutof;
                                percentKnown = true;
                                break;
                            }
                        }
                        catch (Exception) { }
                    }
                }

                if (!percentKnown)
                    percent = 0.0f;
                if (percent > 100.0f)
                    percent = 100.0f;

                CreatureLootItemParsing currentItemParsing = allLootData[i] as CreatureLootItemParsing;

                allLootData[i].questRequired = (currentItemParsing != null && currentItemParsing.classs == 12) ? "1" : "0";
                allLootData[i].percent = Tools.NormalizeFloat(percent);
                allLootData[i].mode = currentMode;
                if (allLootData[i].stack == null || allLootData[i].stack.Length == 0)
                    allLootData[i].stack = new int[] { 1, 1 };
                lootsData.Add(allLootData[i]);
            }

            m_creatureLootDatas = lootsData.ToArray();
        }

        public void SetCreatureSkinningData(CreatureLootItemParsing[] creatureSkinningDatas, int totalCount)
        {
            for (uint i = 0; i < creatureSkinningDatas.Length; ++i)
            {
                int outof = creatureSkinningDatas[i].outof > 0 ? creatureSkinningDatas[i].outof : totalCount;
                float percent = outof > 0 ? (float)creatureSkinningDatas[i].count * 100 / (float)outof : 0;

                creatureSkinningDatas[i].percent = Tools.NormalizeFloat(percent);
            }

            m_creatureSkinningDatas = creatureSkinningDatas;
        }

        public void SetCreaturePickpocketData(CreatureLootItemParsing[] creaturePickpocketDatas, int totalCount)
        {
            for (uint i = 0; i < creaturePickpocketDatas.Length; ++i)
            {
                int outof = creaturePickpocketDatas[i].outof > 0 ? creaturePickpocketDatas[i].outof : totalCount;
                float percent = outof > 0 ? (float)creaturePickpocketDatas[i].count * 100 / (float)outof : 0;

                creaturePickpocketDatas[i].percent = Tools.NormalizeFloat(percent);
            }

            m_creaturePickpocketDatas = creaturePickpocketDatas;
        }

        private int GetFactionFromReact()
        {
            if (m_creatureTemplateData.react == null)
                return 14;

            if (m_creatureTemplateData.react[(int)reactOrder.ALLIANCE] == "1" && m_creatureTemplateData.react[(int)reactOrder.HORDE] == "1")
                return 35; // Villain
            else if (m_creatureTemplateData.react[(int)reactOrder.ALLIANCE] == "1" && m_creatureTemplateData.react[(int)reactOrder.HORDE] == "-1")
                return 11; // Stormwind
            else if (m_creatureTemplateData.react[(int)reactOrder.ALLIANCE] == "-1" && m_creatureTemplateData.react[(int)reactOrder.HORDE] == "1")
                return 85; // Orgrimmar
            else if (m_creatureTemplateData.react[(int)reactOrder.ALLIANCE] == "0" && m_creatureTemplateData.react[(int)reactOrder.HORDE] == "0")
                return 2240; // Neutral

            return 14;
        }

        public override String GetSQLRequest()
        {
            String returnSql = "";

            if (m_creatureTemplateData.id == 0 || isError)
                return returnSql;

            // Creature Template. The tooltip/XML fallback format
            // has no level/type/family: never write a template
            // with zeros over the real one.
            if (m_fromFallbackFormat && (IsCheckboxChecked("template") || IsCheckboxChecked("simple faction") || IsCheckboxChecked("money")))
                returnSql += "-- Template/faction/money skipped: Wowhead full page could not be read, only the tooltip format (name only).\n";
            if (!m_fromFallbackFormat && IsCheckboxChecked("template"))
            {
                // AzerothCore: no modelid1 column; the display id
                // lives in creature_template_model.
                m_creatureTemplateBuilder = new SqlBuilder("creature_template", "entry");
                m_creatureTemplateBuilder.SetFieldsNames("minlevel", "maxlevel", "name", "subname", "rank", "type", "family");

                int rank = m_creatureTemplateData.classification;
                if (rank < 0 || rank > 4)
                    rank = m_isBoss ? 3 : 0;
                m_creatureTemplateBuilder.AppendFieldsValue(m_creatureTemplateData.id, m_creatureTemplateData.minlevel, m_creatureTemplateData.maxlevel, m_creatureTemplateData.name, m_subname ?? "", rank, m_creatureTemplateData.type, m_creatureTemplateData.family);
                returnSql += m_creatureTemplateBuilder.ToString() + "\n";

                if (m_modelid > 0)
                {
                    m_creatureTemplateModelBuilder = new SqlBuilder("creature_template_model", "CreatureID");
                    m_creatureTemplateModelBuilder.SetFieldsNames("Idx", "CreatureDisplayID", "DisplayScale", "Probability");

                    m_creatureTemplateModelBuilder.AppendFieldsValue(m_creatureTemplateData.id, "0", m_modelid, "1", "1");
                    returnSql += m_creatureTemplateModelBuilder.ToString() + "\n";
                }
            }

            // faction
            if (!m_fromFallbackFormat && IsCheckboxChecked("simple faction"))
            {
                SqlBuilder m_creatureFactionBuilder = new SqlBuilder("creature_template", "entry", SqlQueryType.Update);
                m_creatureFactionBuilder.SetFieldsNames("faction");

                m_creatureFactionBuilder.AppendFieldsValue(m_creatureTemplateData.id, m_faction);
                returnSql += m_creatureFactionBuilder.ToString() + "\n";
            }

            // Creature Template
            if (!m_fromFallbackFormat && IsCheckboxChecked("money"))
            {
                SqlBuilder m_creatureMoneyBuilder = new SqlBuilder("creature_template", "entry", SqlQueryType.Update);
                m_creatureMoneyBuilder.SetFieldsNames("mingold", "maxgold");

                m_creatureMoneyBuilder.AppendFieldsValue(m_creatureTemplateData.id, m_creatureTemplateData.minGold, m_creatureTemplateData.maxGold);
                returnSql += m_creatureMoneyBuilder.ToString() + "\n";
            }

            // Locales
            if (IsCheckboxChecked("locale"))
            {
                LocaleConstant localeIndex = (LocaleConstant)Properties.Settings.Default.localIndex;

                String localeName = localeIndex.ToString();

                if (localeIndex != 0)
                {
                    m_creatureLocalesBuilder = new SqlBuilder("creature_template_locale", "entry");

                    m_creatureLocalesBuilder.SetFieldsNames("locale", "name", "Title");

                    m_creatureLocalesBuilder.AppendFieldsValue(m_creatureTemplateData.id, localeIndex.ToString(), m_creatureTemplateData.name, m_subname ?? "");
                    returnSql += m_creatureLocalesBuilder.ToString() + "\n";
                }
                else
                {
                    m_creatureLocalesBuilder = new SqlBuilder("creature_template", "entry");
                    m_creatureLocalesBuilder.SetFieldsNames("name", "subname");

                    m_creatureLocalesBuilder.AppendFieldsValue(m_creatureTemplateData.id, m_creatureTemplateData.name, m_subname ?? "");
                    returnSql += m_creatureLocalesBuilder.ToString() + "\n";
                }
            }

            if (IsCheckboxChecked("vendor") && m_npcVendorDatas != null)
            {
                m_npcVendorBuilder = new SqlBuilder("npc_vendor", "entry", SqlQueryType.DeleteInsertByPair);
                m_npcVendorBuilder.SetFieldsNames("slot", "item", "maxcount", "incrtime", "ExtendedCost");

                foreach (NpcVendorParsing npcVendorData in m_npcVendorDatas)
                {
                    if (npcVendorData.integerExtendedCost < 0)
                    {
                        returnSql += "-- Vendor item " + npcVendorData.id + " costs emblems/items on Wowhead; skipped, set its ExtendedCost by hand.\n";
                        continue;
                    }
                    m_npcVendorBuilder.AppendFieldsValue(m_creatureTemplateData.id, npcVendorData.slot, npcVendorData.id, npcVendorData.avail, npcVendorData.incrTime, npcVendorData.integerExtendedCost);
                }

                returnSql += m_npcVendorBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("loot")
                && (m_creatureLootDatas == null || m_creatureLootDatas.Length == 0))
            {
                // Never fail silently: loot only exists on the full
                // Wowhead page, not in the tooltip fallback.
                returnSql += m_fromFallbackFormat
                    ? "-- Loot skipped: Wowhead full page could not be read, only the tooltip format (no drops list)."
                        + (String.IsNullOrEmpty(Tools.LastFullPageDiagnostic)
                            ? ""
                            : " Headless browser: " + Tools.LastFullPageDiagnostic + ".")
                        + " Open the page in your browser, save it as pages\\npc-" + m_creatureTemplateData.id + ".html next to the exe, then parse again.\n"
                    : "-- Loot: no drops found on the Wowhead page for this NPC.\n";
            }
            if (IsCheckboxChecked("loot") && m_creatureLootDatas != null)
            {
                bool referenceAdded = false;
                int maxReferenceLoot = 2; // A voir si on peut trouver

                int templateEntry = m_creatureTemplateData.id;
                m_creatureLootBuilder = new SqlBuilder("creature_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                m_creatureLootBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                m_creatureReferenceLootBuilder = new SqlBuilder("reference_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                m_creatureReferenceLootBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                returnSql += "UPDATE creature_template SET lootid = " + templateEntry + " WHERE entry = " + templateEntry + " AND lootid = 0;\n";
                foreach (CreatureLootParsing creatureLootData in m_creatureLootDatas)
                {
                    List<int> entryList = new List<int>();

                    CreatureLootItemParsing creatureLootItemData = null;
                    try
                    {
                        creatureLootItemData = (CreatureLootItemParsing)creatureLootData;
                    }
                    catch (Exception ex) { }

                    CreatureLootCurrencyParsing creatureLootCurrencyData = null;
                    try
                    {
                        creatureLootCurrencyData = (CreatureLootCurrencyParsing)creatureLootData;
                    }
                    catch (Exception ex) { }

                    int minLootCount = creatureLootData.stack != null && creatureLootData.stack.Length >= 1 ? creatureLootData.stack[0] : 1;
                    int maxLootCount = creatureLootData.stack != null && creatureLootData.stack.Length >= 2 ? creatureLootData.stack[1] : minLootCount;

                    // If bonuses, certainly an important loot, set to references
                    if (!IsCheckboxChecked("is dungeon/raid boss") || (creatureLootItemData == null || creatureLootItemData.bonustrees == null))
                    {
                        switch (creatureLootData.mode)
                        {
                            default:
                                entryList.Add(templateEntry);
                                break; ;
                        }

                        foreach (int entry in entryList)
                        {
                            int idMultiplier = creatureLootCurrencyData != null ? -1 : 1;

                            if (idMultiplier < 1)
                                continue;

                            m_creatureLootBuilder.AppendFieldsValue(entry, // Entry
                                                                    creatureLootData.id * idMultiplier, // Item
                                                                    0, // Reference
                                                                    creatureLootData.percent, // Chance
                                                                    creatureLootData.questRequired, // QuestRequired
                                                                    1, // LootMode
                                                                    0, // GroupId
                                                                    minLootCount, // MinCount
                                                                    maxLootCount, // MaxCount
                                                                    ""); // Comment
                        }
                    }
                    else
                    {
                        if (!referenceAdded)
                        {
                            m_creatureLootBuilder.AppendFieldsValue(templateEntry, // Entry
                                                                    0, // Item
                                                                    templateEntry, // Reference
                                                                    100, // Chance
                                                                    0, // QuestRequired
                                                                    1, // LootMode
                                                                    0, // GroupId
                                                                    maxReferenceLoot, // MinCount
                                                                    maxReferenceLoot, // MaxCount
                                                                    ""); // Comment
                            referenceAdded = true;
                        }

                        m_creatureReferenceLootBuilder.AppendFieldsValue(templateEntry, // Entry
                                                                         creatureLootData.id, // Item
                                                                         0, // Reference
                                                                         creatureLootData.percent, // Chance
                                                                         creatureLootData.questRequired, // QuestRequired
                                                                         1, // LootMode
                                                                         1, // GroupId
                                                                         minLootCount, // MinCount
                                                                         maxLootCount, // MaxCount
                                                                         ""); // Comment
                    }

                    if (creatureLootData.percent == "0")
                        m_zeroPercentLootChance = true;                   
                }

                returnSql += m_creatureLootBuilder.ToString() + "\n";
                returnSql += m_creatureReferenceLootBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("skinning") && m_creatureSkinningDatas != null)
            {
                m_creatureSkinningBuilder = new SqlBuilder("skinning_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                m_creatureSkinningBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                returnSql += "UPDATE creature_template SET skinloot = " + m_creatureTemplateData.id + " WHERE entry = " + m_creatureTemplateData.id + " AND skinloot = 0;\n";
                foreach (CreatureLootParsing creatureSkinningData in m_creatureSkinningDatas)
                {
                    m_creatureSkinningBuilder.AppendFieldsValue(m_creatureTemplateData.id, // Entry
                                                                creatureSkinningData.id, // Item
                                                                0, // Reference
                                                                creatureSkinningData.percent, // Chance
                                                                0, // QuestRequired
                                                                1, // LootMode
                                                                0, // GroupId
                                                                creatureSkinningData.stack != null && creatureSkinningData.stack.Length >= 1 ? creatureSkinningData.stack[0] : 1, // MinCount
                                                                creatureSkinningData.stack != null && creatureSkinningData.stack.Length >= 2 ? creatureSkinningData.stack[1] : 1, // MaxCount
                                                                ""); // Comment
                }

                returnSql += m_creatureSkinningBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("pickpocketing") && m_creaturePickpocketDatas != null)
            {
                SqlBuilder m_creaturePickpocketBuilder = new SqlBuilder("pickpocketing_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                m_creaturePickpocketBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                returnSql += "UPDATE creature_template SET pickpocketloot = " + m_creatureTemplateData.id + " WHERE entry = " + m_creatureTemplateData.id + " AND pickpocketloot = 0;\n";
                foreach (CreatureLootParsing creaturePickpocketData in m_creaturePickpocketDatas)
                {
                    int minLootCount = creaturePickpocketData.stack != null && creaturePickpocketData.stack.Length >= 1 ? creaturePickpocketData.stack[0] : 1;
                    int maxLootCount = creaturePickpocketData.stack != null && creaturePickpocketData.stack.Length >= 2 ? creaturePickpocketData.stack[1] : minLootCount;
                    m_creaturePickpocketBuilder.AppendFieldsValue(m_creatureTemplateData.id, creaturePickpocketData.id, 0,
                        creaturePickpocketData.percent, 0, 1, 0, minLootCount, maxLootCount, "");
                }

                returnSql += m_creaturePickpocketBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("trainer") && m_creatureTrainerDatas != null)
            {
                // AzerothCore: trainer_spell is keyed by TrainerId
                // (trainer + creature_default_trainer), not by the
                // creature entry. The creature entry is used as the
                // TrainerId here; check trainer.Type/Requirement and
                // any existing creature_default_trainer row by hand.
                returnSql += "-- Trainer rows use TrainerId = creature entry; verify trainer Type/Requirement before importing.\n";
                returnSql += "INSERT IGNORE INTO `trainer` (`Id`, `Type`, `Requirement`, `Greeting`) VALUES (" + m_creatureTemplateData.id + ", 2, 0, '');\n";
                returnSql += "INSERT IGNORE INTO `creature_default_trainer` (`CreatureId`, `TrainerId`) VALUES (" + m_creatureTemplateData.id + ", " + m_creatureTemplateData.id + ");\n";
                m_creatureTrainerBuilder = new SqlBuilder("trainer_spell", "TrainerId", SqlQueryType.DeleteInsertByPair);
                m_creatureTrainerBuilder.SetFieldsNames("SpellId", "MoneyCost", "ReqSkillLine", "ReqSkillRank", "ReqAbility1", "ReqAbility2", "ReqAbility3", "ReqLevel");

                returnSql += "UPDATE creature_template SET npcflag = npcflag | 16 WHERE entry = " + m_creatureTemplateData.id + ";\n";
                foreach (CreatureTrainerParsing creatureTrainerData in m_creatureTrainerDatas)
                {
                    int reqskill = creatureTrainerData.learnedat > 0 && creatureTrainerData.skill != null && creatureTrainerData.skill.Length > 0 ? creatureTrainerData.skill[0] : 0;
                    m_creatureTrainerBuilder.AppendFieldsValue(m_creatureTemplateData.id, creatureTrainerData.id, creatureTrainerData.trainingcost, reqskill, creatureTrainerData.learnedat, 0, 0, 0, creatureTrainerData.level);
                }

                returnSql += m_creatureTrainerBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("quest starter") && m_creatureQuestStarterDatas != null)
            {
                m_creatureQuestStarterBuilder = new SqlBuilder("creature_queststarter", "id", SqlQueryType.DeleteInsertByPair);
                m_creatureQuestStarterBuilder.SetFieldsNames("quest");

                foreach (QuestStarterEnderParsing creatureQuestStarterData in m_creatureQuestStarterDatas)
                    m_creatureQuestStarterBuilder.AppendFieldsValue(m_creatureTemplateData.id, creatureQuestStarterData.id);

                returnSql += m_creatureQuestStarterBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("quest ender") && m_creatureQuestEnderDatas != null)
            {
                m_creatureQuestEnderBuilder = new SqlBuilder("creature_questender", "id", SqlQueryType.DeleteInsertByPair);
                m_creatureQuestEnderBuilder.SetFieldsNames("quest");

                foreach (QuestStarterEnderParsing creatureQuestEnderData in m_creatureQuestEnderDatas)
                    m_creatureQuestEnderBuilder.AppendFieldsValue(m_creatureTemplateData.id, creatureQuestEnderData.id);

                returnSql += m_creatureQuestEnderBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("abilities") && m_creatureAbilityDatas != null
                && m_creatureAbilityDatas.Length > 0)
            {
                // Spells the NPC casts, in page order:
                // creature_template_spell (CreatureID, Index, Spell).
                // The table is keyed by (CreatureID, Index), so
                // the generated SQL replaces this creature's spell
                // list as a whole; review it first, Wowhead also
                // lists aura/triggered spells that do not belong
                // in the template.
                returnSql += "-- Abilities: replaces creature_template_spell rows for NPC " + m_creatureTemplateData.id + "; review before importing, Wowhead may list aura/triggered spells.\n";
                SqlBuilder abilitiesBuilder = new SqlBuilder("creature_template_spell", "CreatureID", SqlQueryType.DeleteInsert);
                abilitiesBuilder.SetFieldsNames("Spell", "Index");
                int abilityIndex = 0;
                List<int> seenAbilities = new List<int>();
                foreach (CreatureAbilityParsing abilityData in m_creatureAbilityDatas)
                {
                    if (abilityData.id <= 0 || seenAbilities.Contains(abilityData.id))
                        continue;
                    seenAbilities.Add(abilityData.id);
                    abilitiesBuilder.AppendFieldsValue(m_creatureTemplateData.id, abilityData.id, abilityIndex++);
                }
                returnSql += abilitiesBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("abilities") && (m_creatureAbilityDatas == null || m_creatureAbilityDatas.Length == 0))
                returnSql += "-- Abilities: no abilities list found on the Wowhead page for NPC " + m_creatureTemplateData.id + ".\n";
            if (IsCheckboxChecked("vendor") && (m_npcVendorDatas == null || m_npcVendorDatas.Length == 0))
                returnSql += "-- Vendor: no sells list found on the Wowhead page for NPC " + m_creatureTemplateData.id + ".\n";
            if (IsCheckboxChecked("skinning") && (m_creatureSkinningDatas == null || m_creatureSkinningDatas.Length == 0))
                returnSql += "-- Skinning: no skinning list found on the Wowhead page for NPC " + m_creatureTemplateData.id + ".\n";
            if (IsCheckboxChecked("pickpocketing") && (m_creaturePickpocketDatas == null || m_creaturePickpocketDatas.Length == 0))
                returnSql += "-- Pickpocketing: no pickpocketing list found on the Wowhead page for NPC " + m_creatureTemplateData.id + ".\n";
            if (IsCheckboxChecked("trainer") && (m_creatureTrainerDatas == null || m_creatureTrainerDatas.Length == 0))
                returnSql += "-- Trainer: no teaches list found on the Wowhead page for NPC " + m_creatureTemplateData.id + ".\n";
            if (IsCheckboxChecked("quest starter") && (m_creatureQuestStarterDatas == null || m_creatureQuestStarterDatas.Length == 0))
                returnSql += "-- Quest starter: NPC " + m_creatureTemplateData.id + " starts no quest on the Wowhead page.\n";
            if (IsCheckboxChecked("quest ender") && (m_creatureQuestEnderDatas == null || m_creatureQuestEnderDatas.Length == 0))
                returnSql += "-- Quest ender: NPC " + m_creatureTemplateData.id + " ends no quest on the Wowhead page.\n";
            if (IsCheckboxChecked("is dungeon/raid boss") && String.IsNullOrWhiteSpace(returnSql))
                returnSql += "-- Boss flag only changes loot grouping; mark loot/template too to generate SQL.\n";

            return returnSql;
        }

        private int m_faction;
        private bool m_isBoss;
        private int m_modelid;
        private String m_subname;
        private bool m_fromFallbackFormat;

        protected CreatureTemplateParsing m_creatureTemplateData;
        protected NpcVendorParsing[] m_npcVendorDatas;
        protected CreatureLootParsing[] m_creatureLootDatas;
        protected CreatureLootItemParsing[] m_creatureSkinningDatas;
        protected CreatureLootItemParsing[] m_creaturePickpocketDatas;
        protected CreatureTrainerParsing[] m_creatureTrainerDatas;
        protected QuestStarterEnderParsing[] m_creatureQuestStarterDatas;
        protected QuestStarterEnderParsing[] m_creatureQuestEnderDatas;
        protected CreatureAbilityParsing[] m_creatureAbilityDatas;

        protected SqlBuilder m_creatureTemplateBuilder;
        protected SqlBuilder m_creatureTemplateModelBuilder;
        protected SqlBuilder m_creatureLocalesBuilder;
        protected SqlBuilder m_npcVendorBuilder;
        protected SqlBuilder m_creatureLootBuilder;
        protected SqlBuilder m_creatureReferenceLootBuilder;
        protected SqlBuilder m_creatureSkinningBuilder;
        protected SqlBuilder m_creatureTrainerBuilder;
        protected SqlBuilder m_creatureQuestStarterBuilder;
        protected SqlBuilder m_creatureQuestEnderBuilder;
    }
}
