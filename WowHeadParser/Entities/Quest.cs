/*
 * * Created by Traesh for AshamaneProject (https://github.com/AshamaneProject)
 */
using Newtonsoft.Json;
using Sql;
using System;
using System.Collections.Generic;
using System.Xml;

namespace WowHeadParser.Entities
{
    class Quest : Entity
    {
        struct QuestTemplateParsing
        {
            public int id;
            public int category;
            public int category2;
            public int[] currencyrewards;
            public int money;
            public string name;
            public int level;
            public int reqlevel;
            public int side;
            public int type;
        }

        public Quest() : base()
        {
            m_builderStarter = new SqlBuilder("creature_queststarter", "id");
            m_builderStarter.SetFieldsNames("quest");

            m_builderEnder = new SqlBuilder("creature_questender", "id");
            m_builderEnder.SetFieldsNames("quest");

            m_builderSerieWithPrevious = new SqlBuilder("quest_template_addon", "ID", SqlQueryType.Update);
            m_builderSerieWithPrevious.SetFieldsNames("PrevQuestID", "ExclusiveGroup");

            m_builderSerieWithoutPrevious = new SqlBuilder("quest_template_addon", "ID", SqlQueryType.Update);
            m_builderSerieWithoutPrevious.SetFieldsNames("ExclusiveGroup");

            m_builderRequiredTeam = new SqlBuilder("quest_template", "ID", SqlQueryType.Update);

            m_builderRequiredClass = new SqlBuilder("quest_template_addon", "ID", SqlQueryType.Update);
            m_builderRequiredClass.SetFieldsNames("AllowableClasses");

            m_builderGoStarter = new SqlBuilder("gameobject_queststarter", "id");
            m_builderGoStarter.SetFieldsNames("quest");

            m_builderGoEnder = new SqlBuilder("gameobject_questender", "id");
            m_builderGoEnder.SetFieldsNames("quest");
        }

        public Quest(int id) : this()
        {
            m_data.id = id;
        }

        public override String GetWowheadUrl()
        {
            return GetWowheadBaseUrl() + "/quest=" + m_data.id;
        }

        public override List<Entity> GetIdsFromZone(String zoneId, String zoneHtml)
        {
            String creatureJSon = Tools.ExtractListviewData(zoneHtml, "quests");

            List<Entity> tempArray = new List<Entity>();
            if (creatureJSon != null)
            {
                List<CreatureTemplateParsing> parsingArray = JsonConvert.DeserializeObject<List<CreatureTemplateParsing>>(creatureJSon);
                foreach (CreatureTemplateParsing creatureTemplateStruct in parsingArray)
                {
                    Quest questTemplate = new Quest(creatureTemplateStruct.id);
                    tempArray.Add(questTemplate);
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
            String questHtml = Tools.GetHtmlFromWowhead(GetWowheadUrl());

            if (String.IsNullOrWhiteSpace(questHtml) || Tools.IsFetchBlocked(questHtml) || Tools.IsNotFoundPage(questHtml))
                return FailParse(Tools.DescribeFetchFailure(GetWowheadUrl()));

            bool entityFound = Tools.HasEntityLink(questHtml, "quest", m_data.id);
            String questDataJSon = Tools.ExtractEntityData(questHtml, "g_quests", m_data.id);
            if (questDataJSon != null)
            {
                int requestedId = m_data.id;
                m_data = JsonConvert.DeserializeObject<QuestTemplateParsing>(questDataJSon);
                if (m_data.id == 0)
                    m_data.id = requestedId;
                entityFound = true;
            }
            if (IsCheckboxChecked("template") || IsCheckboxChecked("locale"))
                optionSelected = true;

            if (IsCheckboxChecked("starter/ender"))
            {
                // WotLK quest pages list starters/enders as listviews;
                // the template tells creature from gameobject rows.
                foreach (String listviewId in new String[] { "starts", "started-by", "start", "ends", "ended-by", "end" })
                {
                    String rowsJson = Tools.ExtractListviewData(questHtml, listviewId);
                    if (rowsJson == null)
                        continue;

                    String template = Tools.ExtractListviewTemplate(questHtml, listviewId);
                    dynamic rows = JsonConvert.DeserializeObject<dynamic>(rowsJson);
                    List<int> seen = new List<int>();
                    foreach (dynamic row in rows)
                    {
                        int relationId = row["id"].ToObject<int>();
                        if (seen.Contains(relationId))
                            continue;
                        seen.Add(relationId);
                        m_hasStarterEnderRows = true;

                        if (template == "object")
                        {
                            if (listviewId.StartsWith("start"))
                                m_builderGoStarter.AppendFieldsValue(relationId, m_data.id);
                            else
                                m_builderGoEnder.AppendFieldsValue(relationId, m_data.id);
                        }
                        else
                        {
                            if (listviewId.StartsWith("start"))
                                m_builderStarter.AppendFieldsValue(relationId, m_data.id);
                            else
                                m_builderEnder.AppendFieldsValue(relationId, m_data.id);
                        }
                    }
                    optionSelected = true;
                }
                // Quick Facts fallback: current quest pages may show
                // Start:/End: links without starts/ends listviews
                // (quest 2040, Underground Assault, is one of them).
                if (!m_hasStarterEnderRows)
                {
                    foreach (System.Text.RegularExpressions.Match match in
                        System.Text.RegularExpressions.Regex.Matches(questHtml,
                            @"(Start|End):\s*(?:\[[^\]]*\]\s*)?<a[^>]+href=""[^""]*?/(npc|object)=(\d+)"))
                    {
                        int relationId = Int32.Parse(match.Groups[3].Value);
                        bool isStart = match.Groups[1].Value == "Start";
                        if (match.Groups[2].Value == "object")
                        {
                            if (isStart) m_builderGoStarter.AppendFieldsValue(relationId, m_data.id);
                            else m_builderGoEnder.AppendFieldsValue(relationId, m_data.id);
                        }
                        else
                        {
                            if (isStart) m_builderStarter.AppendFieldsValue(relationId, m_data.id);
                            else m_builderEnder.AppendFieldsValue(relationId, m_data.id);
                        }
                        m_hasStarterEnderRows = true;
                    }
                    if (m_hasStarterEnderRows)
                        optionSelected = true;
                }
            }

            if (IsCheckboxChecked("serie"))
            {
                String seriePattern = "(<table class=\"series\">.+?</table>)";

                String questSerieXml = Tools.ExtractJsonFromWithPattern(questHtml, seriePattern);
                if (questSerieXml != null)
                {
                    SetSerie(questSerieXml);
                    optionSelected = true;
                }
            }

            if (IsCheckboxChecked("class"))
            {
                String classLinePattern = @"\[li\](?:Class|Classes): (.+)\[\\/li\]\[li\]\[icon name=quest_start\]";

                String questClassLineJSon = Tools.ExtractJsonFromWithPattern(questHtml, classLinePattern);
                if (questClassLineJSon != null)
                {
                    List<String> questClass = Tools.ExtractListJsonFromWithPattern(questClassLineJSon, @"\[class=(\d+)\]");
                    SetClassRequired(questClass);
                }
                else
                    m_builderRequiredClass.AppendFieldsValue(m_data.id, 0);
                optionSelected = true;
            }

            if (IsCheckboxChecked("team"))
            {
                bool isAlliance = questHtml.Contains(@"Side: [span class=icon-alliance]Alliance[\/span]");
                bool isHorde = questHtml.Contains(@"Side: [span class=icon-horde]Horde[\/span]");

                SetTeam(isAlliance, isHorde);
                optionSelected = true;
            }

            if (optionSelected || entityFound)
                return true;
            return FailParse("unexpected Wowhead page format: " + GetWowheadUrl());
        }

        public void SetData(dynamic questData)
        {
            // Save starter and ender IDs to avoid duplicates that Wowhead sometimes has
            List<int> starterIDs = new List<int>();
            List<int> enderIDs = new List<int>();

            foreach (dynamic objective in questData.objectives)
            {
                foreach (dynamic zoneid in objective)
                {
                    foreach (dynamic levels in zoneid.levels)
                    {
                        dynamic objectiveData = levels.First;
                        if (objectiveData is Newtonsoft.Json.Linq.JArray)
                        {
                            for (int i = 0; i < objectiveData.Count; i++)
                            {
                                int npcID = objectiveData[i]["id"].ToObject<int>();

                                if (objectiveData[i]["point"] == "start" && !starterIDs.Contains(npcID))
                                {
                                    m_builderStarter.AppendFieldsValue(objectiveData[i]["id"], m_data.id);
                                    starterIDs.Add(npcID);
                                }

                                if (objectiveData[i]["point"] == "end" && !enderIDs.Contains(npcID))
                                {
                                    m_builderEnder.AppendFieldsValue(objectiveData[i]["id"], m_data.id);
                                    enderIDs.Add(npcID);
                                }
                            }

                        } else
                        {
                            if (objectiveData["point"] == "start")
                                m_builderStarter.AppendFieldsValue(objectiveData["id"], m_data.id);

                            if (objectiveData["point"] == "end")
                                m_builderEnder.AppendFieldsValue(objectiveData["id"], m_data.id);
                        }
                    }
                }
            }
        }

        public void SetSerie(String serieXml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(serieXml);

                XmlNodeList trs = doc.DocumentElement.SelectNodes("tr");
                Dictionary<int, List<String>> questInSerieByStep = new Dictionary<int, List<String>>();
                int step = 0;

                foreach (XmlNode tr in trs)
                {
                    int currentStep = step++;
                    questInSerieByStep.Add(currentStep, new List<string>());

                    XmlNode td = tr.SelectSingleNode("td");

                    if (td == null)
                        continue;

                    XmlNode div = td.SelectSingleNode("div");

                    if (div == null)
                        continue;
                    
                    XmlNode b           = div.SelectSingleNode("b");
                    XmlNodeList aList   = div.SelectNodes("a");

                    // Current quest is writed with a simple "b" html tag
                    if (div.SelectSingleNode("b") != null)
                        questInSerieByStep[currentStep].Add(m_data.id.ToString());

                    foreach (XmlNode a in aList)
                    {
                        XmlNode hrefAttr = a.Attributes.GetNamedItem("href");

                        if (hrefAttr == null)
                            continue;

                        String href = hrefAttr.Value;
                        System.Text.RegularExpressions.Match hrefMatch =
                            System.Text.RegularExpressions.Regex.Match(href, @"quest=(\d+)");
                        if (!hrefMatch.Success)
                            continue;
                        String questId = hrefMatch.Groups[1].Value;

                        questInSerieByStep[currentStep].Add(questId);
                    }
                }

                if (questInSerieByStep.Count < 2)
                    return;

                for (int i = questInSerieByStep.Count - 1; i >= 0; --i)
                {
                    String previousQuest = i > 0 ? questInSerieByStep[i - 1][0]: "";

                    String exclusiveGroup = "0";
                    if (questInSerieByStep[i].Count > 1)
                        exclusiveGroup = "-" + questInSerieByStep[i][0];

                    foreach (String questId in questInSerieByStep[i])
                    {
                        if (previousQuest != "")
                            m_builderSerieWithPrevious.AppendFieldsValue(questId, previousQuest, exclusiveGroup);
                        else
                            m_builderSerieWithoutPrevious.AppendFieldsValue(questId, exclusiveGroup);
                    }
                }
            }
            catch (Exception ex)
            { }
        }

        public void SetTeam(bool isAlliance, bool isHorde)
        {
            // AzerothCore quest_template.AllowableRaces mask:
            // Alliance 1101, Horde 690, both/unknown 0 (all races).
            Int32 races = isAlliance && !isHorde ? 1101 : isHorde && !isAlliance ? 690 : 0;

            m_builderRequiredTeam.SetFieldsNames("AllowableRaces");
            m_builderRequiredTeam.AppendFieldsValue(m_data.id, races);
        }

        public void SetClassRequired(List<String> classIds)
        {
            UInt32 classMask = 0;
            foreach (String classId in classIds)
            {
                classMask += Tools.GetClassMaskFromClassId(classId);
            }

            if (classMask != 0)
                m_builderRequiredClass.AppendFieldsValue(m_data.id, classMask);
        }

        public override String GetSQLRequest()
        {
            String sqlRequest = "";

            if (IsCheckboxChecked("template"))
            {
                if (!String.IsNullOrEmpty(m_data.name))
                {
                    List<String> fields = new List<String>();
                    List<String> values = new List<String>();
                    fields.Add("LogTitle"); values.Add(m_data.name);
                    if (m_data.level > 0) { fields.Add("QuestLevel"); values.Add(m_data.level.ToString()); }
                    if (m_data.reqlevel > 0) { fields.Add("MinLevel"); values.Add(m_data.reqlevel.ToString()); }
                    // money/type come with the entity data but were
                    // never written (negative money = required).
                    if (m_data.money != 0) { fields.Add("RewardMoney"); values.Add(m_data.money.ToString()); }
                    if (m_data.type > 0) { fields.Add("QuestType"); values.Add(m_data.type.ToString()); }
                    SqlBuilder templateBuilder = new SqlBuilder("quest_template", "ID", SqlQueryType.InsertOrUpdate);
                    templateBuilder.SetFieldsNames(fields.ToArray());
                    templateBuilder.AppendFieldsValue(m_data.id, values.ToArray());
                    sqlRequest += templateBuilder.ToString() + "\n";
                }
                else
                    sqlRequest += "-- Template skipped: quest name not found on the Wowhead page.\n";
            }

            if (IsCheckboxChecked("locale"))
            {
                int localeIndex = Properties.Settings.Default.localIndex;
                String locale = "";
                switch (localeIndex)
                {
                    case 1: locale = "koKR"; break;
                    case 2: locale = "frFR"; break;
                    case 3: locale = "deDE"; break;
                    case 4: locale = "zhCN"; break;
                    case 5: locale = "zhTW"; break;
                    case 6: locale = "esES"; break;
                    case 7: locale = "esMX"; break;
                    case 8: locale = "ruRU"; break;
                    case 9: locale = "ptBR"; break;
                    case 10: locale = "itIT"; break;
                }
                if (locale != "" && !String.IsNullOrEmpty(m_data.name))
                {
                    SqlBuilder localeBuilder = new SqlBuilder("quest_template_locale", "ID", SqlQueryType.InsertOrUpdate);
                    localeBuilder.SetFieldsNames("locale", "LogTitle");
                    localeBuilder.AppendFieldsValue(m_data.id, locale, m_data.name);
                    sqlRequest += localeBuilder.ToString() + "\n";
                }
                else
                    sqlRequest += "-- Locale skipped: English (www) has no quest_template_locale row; pick another language, or use template for the English title.\n";
            }

            if (IsCheckboxChecked("starter/ender"))
            {
                sqlRequest += m_builderStarter.ToString() + m_builderEnder.ToString()
                    + m_builderGoStarter.ToString() + m_builderGoEnder.ToString();
            }

            if (IsCheckboxChecked("serie"))
            {
                sqlRequest += m_builderSerieWithPrevious.ToString();
                sqlRequest += m_builderSerieWithoutPrevious.ToString();
            }

            if (IsCheckboxChecked("team"))
            {
                sqlRequest += m_builderRequiredTeam.ToString();
            }

            if (IsCheckboxChecked("class"))
            {
                sqlRequest += m_builderRequiredClass.ToString();
            }

            if (IsCheckboxChecked("starter/ender") && !m_hasStarterEnderRows)
                sqlRequest += "-- Starter/ender: no starter or ender found on the Wowhead page for quest " + m_data.id + ".\n";
            if (IsCheckboxChecked("serie") && String.IsNullOrWhiteSpace(m_builderSerieWithPrevious.ToString() + m_builderSerieWithoutPrevious.ToString()))
                sqlRequest += "-- Serie: no quest series found on the Wowhead page for quest " + m_data.id + ".\n";
            if (IsCheckboxChecked("class") && String.IsNullOrWhiteSpace(m_builderRequiredClass.ToString()))
                sqlRequest += "-- Class: no class restriction found on the Wowhead page for quest " + m_data.id + " (all classes).\n";

            return sqlRequest;
        }

        private QuestTemplateParsing m_data;
        private bool m_hasStarterEnderRows;

        protected SqlBuilder m_builderStarter;
        protected SqlBuilder m_builderEnder;
        protected SqlBuilder m_builderGoStarter;
        protected SqlBuilder m_builderGoEnder;
        protected SqlBuilder m_builderSerieWithPrevious;
        protected SqlBuilder m_builderSerieWithoutPrevious;
        protected SqlBuilder m_builderRequiredTeam;
        protected SqlBuilder m_builderRequiredClass;
    }
}
