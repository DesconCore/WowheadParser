/*
 * * Created by Traesh for AshamaneProject (https://github.com/AshamaneProject)
 */
using Newtonsoft.Json;
using Sql;
using System;
using System.Collections.Generic;

namespace WowHeadParser.Entities
{
    class Item : Entity
    {
        struct ItemParsing
        {
            public int id;
            public string name;
            public string namedesc;
            public string description;
            public List<int> specs;
            public int level;
            public int classs;
            public int subclass;
            public int quality;
            public int reqlevel;
            public int slot;
        }

        public struct ItemSpellParsing
        {
            public int id;
        }

        public struct ItemCreateItemParsing
        {
            public int id;
        }

        public struct ItemLootTemplateParsing
        {
            public int id;
            public int count;
            public int outof;
            public int[] stack;
        }

        public struct ItemDroppedByTemplateParsing
        {
            public int id;
            public int count;
            public int outof;
        }

        public struct ItemSoldByTemplateParsing
        {
            public int id;
            public int avail;
            public dynamic cost;
        }

        public Item()
        {
            m_data.id = 0;
        }

        public Item(int id)
        {
            m_data.id = id;
        }

        public override String GetWowheadUrl()
        {
            return GetWowheadBaseUrl() + "/item=" + m_data.id;
        }

        public override bool ParseSingleJson(int id = 0)
        {
            if (m_data.id == 0 && id == 0)
                return false;
            else if (m_data.id == 0 && id != 0)
                m_data.id = id;

            bool optionSelected = false;
            String itemHtml = Tools.GetHtmlFromWowhead(GetWowheadUrl());

            if (String.IsNullOrWhiteSpace(itemHtml) || Tools.IsFetchBlocked(itemHtml) || Tools.IsNotFoundPage(itemHtml))
                return FailParse(Tools.DescribeFetchFailure(GetWowheadUrl()));

            bool entityFound = Tools.HasEntityLink(itemHtml, "item", m_data.id);
            String itemDataJSon = Tools.ExtractEntityData(itemHtml, "g_items", m_data.id);
            if (itemDataJSon != null)
            {
                int requestedId = m_data.id;
                m_data = JsonConvert.DeserializeObject<ItemParsing>(itemDataJSon);
                if (m_data.id == 0)
                    m_data.id = requestedId;
                entityFound = true;
            }

            if (IsCheckboxChecked("locale"))
                optionSelected = true;

            if (IsCheckboxChecked("template"))
                optionSelected = true;

            /* We currently don't use an item's quality for anything
            String qualityPattern = @"_\[" + m_data.id + @"\]" + "={\"name_frfr\":\"(?:.+?)\",\"quality\":([0-9])";

            String itemQuality = Tools.ExtractJsonFromWithPattern(itemHtml, qualityPattern);
            if (itemQuality != null)
            {
                Int32.TryParse(itemQuality, out m_data.quality);
            }
            */

            if (IsCheckboxChecked("create item"))
            {
                String itemSpellJSon = Tools.ExtractListviewData(itemHtml, "reagent-for");
                if (itemSpellJSon != null)
                {
                    m_itemSpellDatas = JsonConvert.DeserializeObject<ItemSpellParsing[]>(itemSpellJSon);
                    optionSelected = true;
                }

                String itemCreateJSon = Tools.ExtractListviewData(itemHtml, "creates");
                if (itemCreateJSon != null)
                {
                    m_itemCreateItemDatas = JsonConvert.DeserializeObject<ItemCreateItemParsing[]>(itemCreateJSon);
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("loot"))
            {
                m_lootMaxCount = Tools.ExtractListviewTotalCount(itemHtml, "contains");
                String itemLootTemplateJSon = Tools.ExtractListviewData(itemHtml, "contains");
                if (itemLootTemplateJSon != null)
                {
                    m_itemLootTemplateDatas = JsonConvert.DeserializeObject<ItemLootTemplateParsing[]>(itemLootTemplateJSon);
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("dropped by"))
            {
                String itemDroppedByJson = Tools.ExtractListviewData(itemHtml, "dropped-by");
                if (itemDroppedByJson != null)
                {
                    m_itemDroppedByDatas = JsonConvert.DeserializeObject<ItemDroppedByTemplateParsing[]>(itemDroppedByJson);
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("sold by"))
            {
                String itemSoldByJson = Tools.ExtractListviewData(itemHtml, "sold-by");
                if (itemSoldByJson != null)
                {
                    m_itemSoldByDatas = JsonConvert.DeserializeObject<ItemSoldByTemplateParsing[]>(itemSoldByJson);
                    optionSelected = true;
                }
            }

            // More Wowhead lists that map straight to AzerothCore:
            // disenchanting/prospecting/milling yields and the
            // chests/containers this item is contained in.
            foreach (String extraOption in new String[] { "disenchanting", "prospecting", "milling" })
            {
                if (!IsCheckboxChecked(extraOption))
                    continue;
                String extraJson = Tools.ExtractListviewData(itemHtml, extraOption);
                if (extraJson == null)
                    continue;
                ItemLootTemplateParsing[] extraDatas =
                    JsonConvert.DeserializeObject<ItemLootTemplateParsing[]>(extraJson);
                if (extraOption == "disenchanting") m_itemDisenchantDatas = extraDatas;
                else if (extraOption == "prospecting") m_itemProspectingDatas = extraDatas;
                else m_itemMillingDatas = extraDatas;
                optionSelected = true;
            }

            // Quest relations: reward-from / objective-of lists
            // (aliases cover Wowhead listview id variants).
            foreach (String questOption in new String[] { "reward from", "objective of" })
            {
                if (!IsCheckboxChecked(questOption))
                    continue;
                String questJson = null;
                foreach (String listviewId in questOption == "reward from"
                    ? new String[] { "reward-from-quest", "reward-from", "rewards-from-quest" }
                    : new String[] { "objective-of-quest", "objective-of", "objectives-of-quest" })
                {
                    questJson = Tools.ExtractListviewData(itemHtml, listviewId);
                    if (questJson != null) break;
                }
                if (questJson == null) continue;
                ItemCreateItemParsing[] questDatas =
                    JsonConvert.DeserializeObject<ItemCreateItemParsing[]>(questJson);
                if (questOption == "reward from") m_itemRewardFromDatas = questDatas;
                else m_itemObjectiveOfDatas = questDatas;
                optionSelected = true;
            }

            if (IsCheckboxChecked("contained in"))
            {
                String containedObjectJson = Tools.ExtractListviewData(itemHtml, "contained-in-object");
                if (containedObjectJson != null)
                {
                    m_itemContainedObjectDatas =
                        JsonConvert.DeserializeObject<ItemLootTemplateParsing[]>(containedObjectJson);
                    optionSelected = true;
                }
                String containedItemJson = Tools.ExtractListviewData(itemHtml, "contained-in-item");
                if (containedItemJson != null)
                {
                    m_itemContainedItemDatas =
                        JsonConvert.DeserializeObject<ItemLootTemplateParsing[]>(containedItemJson);
                    optionSelected = true;
                }
            }

            if (optionSelected || entityFound)
                return true;
            return FailParse("unexpected Wowhead page format: " + GetWowheadUrl());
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
                    // Only fields Wowhead actually gave us: writing 0/'' for the
                    // rest would overwrite good item_template data (a quest item
                    // like Shadowmourne has no dropped-by/sold-by list at all,
                    // so template is the SQL it can produce).
                    List<String> fields = new List<String>();
                    List<String> values = new List<String>();

                    fields.Add("name");
                    values.Add(m_data.name);

                    if (m_data.quality > 0)
                    {
                        fields.Add("Quality");
                        values.Add(m_data.quality.ToString());
                    }

                    if (m_data.level > 0)
                    {
                        fields.Add("ItemLevel");
                        values.Add(m_data.level.ToString());
                    }

                    // class/subclass come with the entity data but
                    // were never written; class 0 (consumable) is
                    // only trusted when a subclass came with it.
                    if (m_data.classs > 0 || m_data.subclass > 0)
                    {
                        fields.Add("class");
                        values.Add(m_data.classs.ToString());
                        fields.Add("subclass");
                        values.Add(m_data.subclass.ToString());
                    }

                    if (m_data.reqlevel > 0)
                    {
                        fields.Add("RequiredLevel");
                        values.Add(m_data.reqlevel.ToString());
                    }
                    if (m_data.slot > 0)
                    {
                        fields.Add("InventoryType");
                        values.Add(m_data.slot.ToString());
                    }
                    if (!String.IsNullOrEmpty(m_data.description))
                    {
                        fields.Add("description");
                        values.Add(m_data.description);
                    }

                    SqlBuilder itemTemplateBuilder = new SqlBuilder("item_template", "entry", SqlQueryType.InsertOrUpdate);
                    itemTemplateBuilder.SetFieldsNames(fields.ToArray());
                    itemTemplateBuilder.AppendFieldsValue(m_data.id, values.ToArray());
                    returnSql += itemTemplateBuilder.ToString() + "\n";
                }
                else
                    returnSql += "-- Template skipped: item name not found on the Wowhead page.\n";
            }

            if (IsCheckboxChecked("locale"))
            {
                int localeIndex = Properties.Settings.Default.localIndex;

                if (localeIndex >= 1 && localeIndex <= 10)
                {
                    SqlBuilder m_itemLocalesBuilder = new SqlBuilder("item_template_locale", "ID", SqlQueryType.InsertOrUpdate);

                    String locale = "";

                    switch (localeIndex)
                    {
                        case 1:  locale = "koKR"; break;
                        case 2:  locale = "frFR"; break;
                        case 3:  locale = "deDE"; break;
                        case 4:  locale = "zhCN"; break;
                        case 5:  locale = "zhTW"; break;
                        case 6:  locale = "esES"; break;
                        case 7:  locale = "esMX"; break;
                        case 8:  locale = "ruRU"; break;
                        case 9:  locale = "ptBR"; break;
                        case 10: locale = "itIT"; break;
                    }

                    m_itemLocalesBuilder.SetFieldsNames("locale", "Name", "Description");
                    m_itemLocalesBuilder.AppendFieldsValue(m_data.id, locale, m_data.name ?? "", m_data.description ?? "");
                    returnSql += m_itemLocalesBuilder.ToString() + "\n";
                }
                else
                    returnSql += "-- Locale skipped: English (www) has no item_template_locale row; pick another language, or use template for the English name.\n";
            }

            if (IsCheckboxChecked("create item") && m_itemCreateItemDatas != null && m_itemCreateItemDatas.Length > 0
                && m_itemSpellDatas != null && m_itemSpellDatas.Length > 0)
            {
                m_spellLootTemplateBuilder = new SqlBuilder("spell_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);

                m_spellLootTemplateBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                foreach (ItemCreateItemParsing itemLootData in m_itemCreateItemDatas)
                    m_spellLootTemplateBuilder.AppendFieldsValue(m_itemSpellDatas[0].id, // Entry
                                                                 itemLootData.id, // Item
                                                                 0, // ReferenceitemLootData
                                                                 "100", // Chance
                                                                 0, // QuestRequired
                                                                 1, // LootMode
                                                                 0, // GroupId
                                                                 "1", // MinCount
                                                                 "1", // MaxCount
                                                                 ""); // Comment

                returnSql += m_spellLootTemplateBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("loot") && m_itemLootTemplateDatas != null)
            {
                m_itemLootTemplateBuilder = new SqlBuilder("item_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                m_itemLootTemplateBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                foreach (ItemLootTemplateParsing itemLootData in m_itemLootTemplateDatas)
                {
                    int outof = itemLootData.outof > 0 ? itemLootData.outof : m_lootMaxCount;
                    String percent = outof > 0 ? Tools.NormalizeFloat((float)itemLootData.count / (float)outof * 100) : "0";

                    int minLootCount = itemLootData.stack != null && itemLootData.stack.Length >= 1 ? itemLootData.stack[0] : 1;
                    int maxLootCount = itemLootData.stack != null && itemLootData.stack.Length >= 2 ? itemLootData.stack[1] : minLootCount;

                    m_itemLootTemplateBuilder.AppendFieldsValue(m_data.id, // Entry
                                                                itemLootData.id, // Item
                                                                0, // Reference
                                                                percent, // Chance
                                                                0, // QuestRequired
                                                                1, // LootMode
                                                                0, // GroupId
                                                                minLootCount, // MinCount
                                                                maxLootCount, // MaxCount
                                                                ""); // Comment
                }

                returnSql += m_itemLootTemplateBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("dropped by") && m_itemDroppedByDatas != null)
            {
                m_itemDroppedByBuilder = new SqlBuilder("creature_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                m_itemDroppedByBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                foreach (ItemDroppedByTemplateParsing itemDroppedByData in m_itemDroppedByDatas)
                {
                    float percent = itemDroppedByData.outof > 0
                        ? ((float)itemDroppedByData.count / (float)itemDroppedByData.outof) * 100.0f : 0;
                    String percentStr = Tools.NormalizeFloat(percent);

                    m_itemDroppedByBuilder.AppendFieldsValue(itemDroppedByData.id, m_data.id, 0, percentStr, 0, 1, 0, "1", "1", "");
                }

                returnSql += m_itemDroppedByBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("sold by") && m_itemSoldByDatas != null)
            {
                SqlBuilder m_itemSoldByBuilder = new SqlBuilder("npc_vendor", "entry", SqlQueryType.DeleteInsertByPair);
                m_itemSoldByBuilder.SetFieldsNames("slot", "item", "maxcount", "incrtime", "ExtendedCost");

                foreach (ItemSoldByTemplateParsing itemSoldByData in m_itemSoldByDatas)
                {
                    bool extendedCost = false;
                    try
                    {
                        extendedCost = (itemSoldByData.cost[1] != null && itemSoldByData.cost[1].Count > 0)
                            || (itemSoldByData.cost[2] != null && itemSoldByData.cost[2].Count > 0);
                    }
                    catch (Exception) { }

                    if (extendedCost)
                    {
                        returnSql += "-- Vendor " + itemSoldByData.id + " sells item " + m_data.id + " for emblems/items; skipped, set its ExtendedCost by hand.\n";
                        continue;
                    }

                    int maxCount = itemSoldByData.avail > 0 ? itemSoldByData.avail : 0;
                    int incrTime = itemSoldByData.avail > 0 ? 3600 : 0;
                    m_itemSoldByBuilder.AppendFieldsValue(itemSoldByData.id, 0, m_data.id, maxCount, incrTime, 0);
                }

                returnSql += m_itemSoldByBuilder.ToString() + "\n";
            }

            // Disenchanting: AzerothCore keys disenchant_loot_template
            // by item_template.DisenchantID, conventionally
            // ItemLevel * 100 + Quality (shared by similar items).
            // The UPDATE only fills an empty DisenchantID, so a
            // custom value is never overwritten; if the item already
            // has a different one, the comment says to check by hand.
            if (IsCheckboxChecked("disenchanting") && m_itemDisenchantDatas != null
                && m_itemDisenchantDatas.Length > 0)
            {
                if (m_data.level > 0 && m_data.quality > 0)
                {
                    int disenchantId = m_data.level * 100 + m_data.quality;
                    returnSql += "-- Disenchanting uses DisenchantID " + disenchantId
                        + " (ItemLevel * 100 + Quality); if item " + m_data.id
                        + " already has a different DisenchantID, check by hand.\n";
                    returnSql += "UPDATE item_template SET DisenchantID = " + disenchantId
                        + " WHERE entry = " + m_data.id + " AND DisenchantID = 0;\n";
                    returnSql += BuildExtraLootSql("disenchant_loot_template", disenchantId, m_itemDisenchantDatas);
                }
                else
                    returnSql += "-- Disenchanting skipped: item level/quality not found, cannot compute DisenchantID for item " + m_data.id + ".\n";
            }

            // Prospecting/milling loot is keyed by the item entry.
            if (IsCheckboxChecked("prospecting") && m_itemProspectingDatas != null
                && m_itemProspectingDatas.Length > 0)
                returnSql += BuildExtraLootSql("prospecting_loot_template", m_data.id, m_itemProspectingDatas);

            if (IsCheckboxChecked("milling") && m_itemMillingDatas != null
                && m_itemMillingDatas.Length > 0)
                returnSql += BuildExtraLootSql("milling_loot_template", m_data.id, m_itemMillingDatas);

            // Contained in: reverse loot - this item inside chests
            // (gameobject_loot_template) and container items
            // (item_loot_template), with the chance from the page.
            if (IsCheckboxChecked("contained in") && m_itemContainedObjectDatas != null
                && m_itemContainedObjectDatas.Length > 0)
            {
                SqlBuilder containedObjectBuilder = new SqlBuilder("gameobject_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                containedObjectBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");
                foreach (ItemLootTemplateParsing containedData in m_itemContainedObjectDatas)
                {
                    returnSql += "UPDATE gameobject_template SET data1 = " + containedData.id
                        + " WHERE entry = " + containedData.id + " AND type IN (3, 50) AND data1 = 0;\n";
                    containedObjectBuilder.AppendFieldsValue(containedData.id, m_data.id, 0,
                        ExtraLootPercent(containedData), 0, 1, 0,
                        containedData.stack != null && containedData.stack.Length >= 1 ? containedData.stack[0] : 1,
                        containedData.stack != null && containedData.stack.Length >= 2 ? containedData.stack[1] : 1, "");
                }
                returnSql += containedObjectBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("contained in") && m_itemContainedItemDatas != null
                && m_itemContainedItemDatas.Length > 0)
            {
                SqlBuilder containedItemBuilder = new SqlBuilder("item_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                containedItemBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");
                foreach (ItemLootTemplateParsing containedData in m_itemContainedItemDatas)
                    containedItemBuilder.AppendFieldsValue(containedData.id, m_data.id, 0,
                        ExtraLootPercent(containedData), 0, 1, 0,
                        containedData.stack != null && containedData.stack.Length >= 1 ? containedData.stack[0] : 1,
                        containedData.stack != null && containedData.stack.Length >= 2 ? containedData.stack[1] : 1, "");
                returnSql += containedItemBuilder.ToString() + "\n";
            }

            // Reward from / objective of: Wowhead does not say
            // the slot, count or choice-vs-guaranteed, so only
            // fill an empty first slot and say to review. A row
            // already set (stock data) is never overwritten.
            if (IsCheckboxChecked("reward from") && m_itemRewardFromDatas != null
                && m_itemRewardFromDatas.Length > 0)
            {
                returnSql += "-- Reward from: fills RewardItem1 only where empty; check choice rewards (RewardChoiceItem) and counts by hand.\n";
                foreach (ItemCreateItemParsing questData in m_itemRewardFromDatas)
                    returnSql += "UPDATE quest_template SET RewardItem1 = " + m_data.id
                        + ", RewardAmount1 = 1 WHERE ID = " + questData.id
                        + " AND RewardItem1 = 0 AND RewardChoiceItem1 <> " + m_data.id + ";\n";
            }
            if (IsCheckboxChecked("objective of") && m_itemObjectiveOfDatas != null
                && m_itemObjectiveOfDatas.Length > 0)
            {
                returnSql += "-- Objective of: fills RequiredItem1 only where empty; check the required count by hand.\n";
                foreach (ItemCreateItemParsing questData in m_itemObjectiveOfDatas)
                    returnSql += "UPDATE quest_template SET RequiredItem1 = " + m_data.id
                        + ", RequiredItemCount1 = 1 WHERE ID = " + questData.id
                        + " AND RequiredItem1 = 0;\n";
            }

            // Checked options with no list on the page explain themselves in
            // the .sql instead of leaving an empty file (quest/crafted items
            // such as Shadowmourne are not dropped, sold or containers).
            if (IsCheckboxChecked("create item") && (m_itemCreateItemDatas == null || m_itemCreateItemDatas.Length == 0
                || m_itemSpellDatas == null || m_itemSpellDatas.Length == 0))
                returnSql += "-- Create item: no creates/reagent-for list on the Wowhead page for item " + m_data.id + ".\n";

            if (IsCheckboxChecked("loot") && (m_itemLootTemplateDatas == null || m_itemLootTemplateDatas.Length == 0))
                returnSql += "-- Loot: item " + m_data.id + " contains nothing on the Wowhead page (not a container).\n";

            if (IsCheckboxChecked("dropped by") && (m_itemDroppedByDatas == null || m_itemDroppedByDatas.Length == 0))
                returnSql += "-- Dropped by: no creature drops item " + m_data.id + " on the Wowhead page (quest/crafted items have no drops list).\n";

            if (IsCheckboxChecked("sold by") && (m_itemSoldByDatas == null || m_itemSoldByDatas.Length == 0))
                returnSql += "-- Sold by: no vendor sells item " + m_data.id + " on the Wowhead page.\n";

            if (IsCheckboxChecked("disenchanting") && (m_itemDisenchantDatas == null || m_itemDisenchantDatas.Length == 0))
                returnSql += "-- Disenchanting: no disenchanting list on the Wowhead page for item " + m_data.id + ".\n";

            if (IsCheckboxChecked("prospecting") && (m_itemProspectingDatas == null || m_itemProspectingDatas.Length == 0))
                returnSql += "-- Prospecting: item " + m_data.id + " is not an ore with a prospecting list on the Wowhead page.\n";

            if (IsCheckboxChecked("milling") && (m_itemMillingDatas == null || m_itemMillingDatas.Length == 0))
                returnSql += "-- Milling: item " + m_data.id + " is not an herb with a milling list on the Wowhead page.\n";

            if (IsCheckboxChecked("reward from") && (m_itemRewardFromDatas == null || m_itemRewardFromDatas.Length == 0))
                returnSql += "-- Reward from: no quest rewards item " + m_data.id + " on the Wowhead page.\n";
            if (IsCheckboxChecked("objective of") && (m_itemObjectiveOfDatas == null || m_itemObjectiveOfDatas.Length == 0))
                returnSql += "-- Objective of: item " + m_data.id + " is no quest objective on the Wowhead page.\n";
            if (IsCheckboxChecked("contained in")
                && (m_itemContainedObjectDatas == null || m_itemContainedObjectDatas.Length == 0)
                && (m_itemContainedItemDatas == null || m_itemContainedItemDatas.Length == 0))
                returnSql += "-- Contained in: no chest/container list on the Wowhead page for item " + m_data.id + ".\n";

            return returnSql;
        }

        private String ExtraLootPercent(ItemLootTemplateParsing data)
        {
            if (data.outof > 0)
                return Tools.NormalizeFloat((float)data.count / (float)data.outof * 100);
            // No denominator on the row: the list itself is the
            // yield table, so treat the row as always present
            // instead of writing Chance 0.
            return "100";
        }

        private String BuildExtraLootSql(String table, int entry, ItemLootTemplateParsing[] datas)
        {
            SqlBuilder builder = new SqlBuilder(table, "Entry", SqlQueryType.DeleteInsertByPair);
            builder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");
            foreach (ItemLootTemplateParsing data in datas)
                builder.AppendFieldsValue(entry, data.id, 0, ExtraLootPercent(data), 0, 1, 0,
                    data.stack != null && data.stack.Length >= 1 ? data.stack[0] : 1,
                    data.stack != null && data.stack.Length >= 2 ? data.stack[1] : 1, "");
            return builder.ToString() + "\n";
        }

        protected int m_lootMaxCount;

        private ItemParsing m_data;
        protected ItemSpellParsing[] m_itemSpellDatas;
        protected ItemCreateItemParsing[] m_itemCreateItemDatas;
        protected ItemLootTemplateParsing[] m_itemLootTemplateDatas;
        protected ItemDroppedByTemplateParsing[] m_itemDroppedByDatas;
        protected ItemSoldByTemplateParsing[] m_itemSoldByDatas;
        protected ItemLootTemplateParsing[] m_itemDisenchantDatas;
        protected ItemLootTemplateParsing[] m_itemProspectingDatas;
        protected ItemLootTemplateParsing[] m_itemMillingDatas;
        protected ItemLootTemplateParsing[] m_itemContainedObjectDatas;
        protected ItemLootTemplateParsing[] m_itemContainedItemDatas;
        protected ItemCreateItemParsing[] m_itemRewardFromDatas;
        protected ItemCreateItemParsing[] m_itemObjectiveOfDatas;

        protected SqlBuilder m_spellLootTemplateBuilder;
        protected SqlBuilder m_itemLootTemplateBuilder;
        protected SqlBuilder m_itemDroppedByBuilder;
    }
}
