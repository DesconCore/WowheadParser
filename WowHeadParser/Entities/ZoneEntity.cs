/*
 * * Created by Traesh for AshamaneProject (https://github.com/AshamaneProject)
 */
using Newtonsoft.Json;
using Sql;
using System;

namespace WowHeadParser.Entities
{
    class ZoneEntity : Entity
    {
        public struct ZoneParsing
        {
            public int id;
            public string name;
        }

        public struct FishingParsing
        {
            public int id;
            public int count;
            public int outof;
            public int[] stack;
        }

        public ZoneEntity()
        {
            m_data.id = 0;
            m_itemMaxCount = 0;
        }

        public ZoneEntity(int id)
        {
            m_data.id = id;
            m_itemMaxCount = 0;
        }

        public override String GetWowheadUrl()
        {
            return GetWowheadBaseUrl() + "/zone=" + m_data.id;
        }

        public override bool ParseSingleJson(int id = 0)
        {
            if (m_data.id == 0 && id == 0)
                return false;
            else if (m_data.id == 0 && id != 0)
                m_data.id = id;

            String zoneHTML = Tools.GetHtmlFromWowhead(GetWowheadUrl());
            if (String.IsNullOrWhiteSpace(zoneHTML) || Tools.IsFetchBlocked(zoneHTML) || Tools.IsNotFoundPage(zoneHTML))
                return FailParse(Tools.DescribeFetchFailure(GetWowheadUrl()));

            m_itemMaxCount = Tools.ExtractListviewTotalCount(zoneHTML, "fishing");
            String fishingJSon = Tools.ExtractListviewData(zoneHTML, "fishing");
            if (fishingJSon != null)
            {
                m_fishingDatas = JsonConvert.DeserializeObject<FishingParsing[]>(fishingJSon);
            }

            return true;
        }

        public override String GetSQLRequest()
        {
            String returnSql = "";

            if (m_data.id == 0 || isError)
                return returnSql;

            if (IsCheckboxChecked("Fishing") && m_fishingDatas != null)
            {
                m_FishingLootTemplateBuilder = new SqlBuilder("fishing_loot_template", "Entry", SqlQueryType.DeleteInsertByPair);
                m_FishingLootTemplateBuilder.SetFieldsNames("Item", "Reference", "Chance", "QuestRequired", "LootMode", "GroupId", "MinCount", "MaxCount", "Comment");

                foreach (FishingParsing fishingLootdata in m_fishingDatas)
                {
                    int outof = fishingLootdata.outof > 0 ? fishingLootdata.outof : m_itemMaxCount;
                    String percent = outof > 0 ? Tools.NormalizeFloat((float)fishingLootdata.count / (float)outof * 100) : "0";
                    int minLootCount = fishingLootdata.stack != null && fishingLootdata.stack.Length >= 1 ? fishingLootdata.stack[0] : 1;
                    int maxLootCount = fishingLootdata.stack != null && fishingLootdata.stack.Length >= 2 ? fishingLootdata.stack[1] : minLootCount;
                    m_FishingLootTemplateBuilder.AppendFieldsValue(m_data.id, fishingLootdata.id, 0, percent, 0, 1, 0, minLootCount, maxLootCount, "");
                }

                returnSql += m_FishingLootTemplateBuilder.ToString() + "\n";
            }

            if (IsCheckboxChecked("Fishing") && (m_fishingDatas == null || m_fishingDatas.Length == 0))
                returnSql += "-- Fishing: no fishing list found on the Wowhead page for zone " + m_data.id + ".\n";

            return returnSql;
        }

        public ZoneParsing m_data;

        protected FishingParsing[] m_fishingDatas;
        protected int m_itemMaxCount;

        protected SqlBuilder m_spellLootTemplateBuilder;
        protected SqlBuilder m_FishingLootTemplateBuilder;
    }
}
