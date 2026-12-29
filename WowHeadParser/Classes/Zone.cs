/*
 * * Created by Traesh for AshamaneProject (https://github.com/AshamaneProject)
 */
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using WowHeadParser.Entities;

namespace WowHeadParser
{
    class Zone
    {
        // Same polite limit as Range mode (was 50 workers hammering
        // Wowhead at once, which only earned anti-bot challenges).
        const int MAX_WORKER = 4;

        public Zone(MainWindow view, String optionName, String fileName = null)
        {
            m_view = view;
            m_zoneId = "0";
            m_fileName = fileName ?? "";
            m_optionName = optionName;
            m_array = new List<Entity>();
        }

        public void Cancel()
        {
            m_cancelled = true;
        }

        public bool StartParsing(String zone)
        {
            Entity askedEntity = m_view.CreateNeededEntity();
            if (askedEntity == null)
                return false;

            m_view.setProgressBar(0);
            m_array.Clear();
            m_nextIndex = 0;
            m_parsedEntitiesCount = 0;
            m_cancelled = false;
            m_timestamp = Tools.GetUnixTimestamp();
            m_lastEstimateTime = 0;
            if (String.IsNullOrEmpty(m_fileName))
                m_fileName = Tools.GetFileNameForCurrentTime(m_optionName);
            m_zoneId = zone;

            String zoneHtml = Tools.GetHtmlFromWowhead(Tools.GetWowheadUrl("zone", zone));
            List<Entity> entityList = askedEntity.GetIdsFromZone(m_zoneId, zoneHtml);
            if (entityList != null)
                m_array.AddRange(entityList);

            if (m_array.Count == 0)
            {
                // An empty zone used to hang forever with the button
                // disabled: no worker ever ran, so nothing finished.
                Tools.AppendSql(m_fileName,
                    "\r\n-- Zone " + m_zoneId + ": no " + m_optionName.TrimStart('_') +
                    " found on the Wowhead zone page, nothing to parse.\r\n");
                m_view.SetWorkDone();
                return true;
            }

            int workers = Math.Min(MAX_WORKER, m_array.Count);
            m_workersLeft = workers;
            for (int i = 0; i < workers; ++i)
            {
                BackgroundWorker worker = new BackgroundWorker();
                worker.WorkerReportsProgress = true;
                worker.DoWork += BackgroundWorkerProcessEntitiesList;
                worker.ProgressChanged += BackgroundWorkerProgressChanged;
                worker.RunWorkerCompleted += BackgroundWorkerProcessEntitiesCompleted;
                worker.RunWorkerAsync();
            }
            return true;
        }

        private void BackgroundWorkerProcessEntitiesList(object sender, DoWorkEventArgs e)
        {
            BackgroundWorker worker = sender as BackgroundWorker;
            while (!m_cancelled)
            {
                int tempIndex = Interlocked.Increment(ref m_nextIndex) - 1;
                if (tempIndex >= m_array.Count)
                    return;
                try
                {
                    m_array[tempIndex].ParseSingleJson();
                }
                catch (Exception)
                {
                    // The reason is written with the entity below.
                }
                Interlocked.Increment(ref m_parsedEntitiesCount);
                if (worker != null)
                    worker.ReportProgress(0);
            }
        }

        private void BackgroundWorkerProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            EstimateSecondsTimeLeft();
        }

        private void BackgroundWorkerProcessEntitiesCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (Interlocked.Decrement(ref m_workersLeft) > 0)
                return;
            AppendAllEntitiesToSql();
            m_view.setProgressBar(100);
            m_view.SetWorkDone();
        }

        void AppendAllEntitiesToSql()
        {
            int written = 0;
            int empty = 0;
            foreach (Entity entity in m_array)
            {
                String sql = null;
                try { sql = entity.GetSQLRequest(); }
                catch (Exception) { }
                if (!String.IsNullOrWhiteSpace(sql))
                {
                    Tools.AppendSql(m_fileName, "\r\n" + sql + "\r\n");
                    ++written;
                }
                else
                {
                    ++empty;
                    String reason = String.IsNullOrWhiteSpace(entity.LastParseMessage)
                        ? "no SQL generated for the selected options"
                        : entity.LastParseMessage.Replace("\r", " ").Replace("\n", " ");
                    Tools.AppendSql(m_fileName,
                        "\r\n-- " + entity.GetWowheadUrl() + ": " + reason + "\r\n");
                }
            }
            int skipped = m_array.Count - m_parsedEntitiesCount;
            Tools.AppendSql(m_fileName,
                "\r\n-- Summary: zone " + m_zoneId + ", " + m_parsedEntitiesCount +
                " of " + m_array.Count + " entitie(s) processed, " + written +
                " with SQL, " + empty + " empty/failed" +
                (skipped > 0 ? ", " + skipped + " skipped (stopped)" : "") + ".\r\n");
        }

        private void EstimateSecondsTimeLeft()
        {
            int parsed = m_parsedEntitiesCount;
            if (parsed <= 0 || m_array.Count <= 0)
                return;

            Int32 unixTimestamp = Tools.GetUnixTimestamp();
            if ((m_lastEstimateTime + 1) >= unixTimestamp)
                return;
            m_lastEstimateTime = unixTimestamp;

            float elapsedSeconds = Math.Max(0, unixTimestamp - m_timestamp);
            float timeByEntity = elapsedSeconds / parsed;
            float estimatedSecondsLeft = timeByEntity * (m_array.Count - parsed);
            if (estimatedSecondsLeft < 0)
                estimatedSecondsLeft = 0;

            m_view.setProgressBar((int)(100.0 * parsed / m_array.Count));
            m_view.SetTimeLeft((Int32)estimatedSecondsLeft);
        }

        private MainWindow m_view;
        private String m_zoneId;
        private String m_fileName;
        private String m_optionName;
        private List<Entity> m_array;
        private int m_nextIndex;
        private int m_parsedEntitiesCount;
        private int m_workersLeft;
        private volatile bool m_cancelled;
        private int m_timestamp;
        private int m_lastEstimateTime;
    }
}
