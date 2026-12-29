/*
 * * Created by Traesh for AshamaneProject (https://github.com/AshamaneProject)
 */
using System;
using System.ComponentModel;
using System.Linq;
using System.Net.Http;
using System.Threading;
using WowHeadParser.Entities;

namespace WowHeadParser
{
    class Range
    {
        // Be polite to Wowhead: few parallel page fetches (the fetch
        // itself is serialized and throttled inside Tools anyway).
        const int MAX_WORKER = 4;

        public Range(MainWindow view, String fileName, String optionName)
        {
            m_view = view;
            m_fileName = fileName;
            m_optionName = optionName;
        }

        public void Cancel()
        {
            m_cancelled = true;
        }

        public bool StartParsing(int from, int to)
        {
            if (from > to)
            {
                int swap = from;
                from = to;
                to = swap;
            }

            m_timestamp = Tools.GetUnixTimestamp();
            m_lastEstimateTime = 0;
            m_from = from;
            m_to = to;
            m_entityTodoCount = to - from + 1;
            m_nextIndex = 0;
            m_parsedEntitiesCount = 0;
            m_sqlCount = 0;
            m_emptyCount = 0;
            m_failedCount = 0;
            m_cancelled = false;

            int workers = Math.Min(MAX_WORKER, m_entityTodoCount);
            m_workersLeft = workers;
            for (int i = 0; i < workers; ++i)
            {
                BackgroundWorker worker = new BackgroundWorker();
                worker.WorkerReportsProgress = true;
                worker.DoWork += BackgroundWorkerProcessEntitiesList;
                worker.ProgressChanged += BackgroundWorkerProgressChanged;
                worker.RunWorkerCompleted += BackgroundWorkerProcessEntitiesCompleted;
                worker.RunWorkerAsync(Tools.InitHttpClient());
            }
            return true;
        }

        // Each worker loops claiming the next ID with Interlocked, so
        // no ID is parsed twice or skipped when workers race.
        private void BackgroundWorkerProcessEntitiesList(object sender, DoWorkEventArgs e)
        {
            BackgroundWorker worker = sender as BackgroundWorker;
            HttpClient webClient = e.Argument as HttpClient;

            while (!m_cancelled)
            {
                int tempIndex = Interlocked.Increment(ref m_nextIndex) - 1;
                if (tempIndex >= m_entityTodoCount)
                    return;

                int id = m_from + tempIndex;
                try
                {
                    Entity entity = m_view.CreateNeededEntity(id);
                    entity.webClient = webClient;
                    if (entity.ParseSingleJson())
                    {
                        String sql = entity.GetSQLRequest();
                        if (String.IsNullOrWhiteSpace(sql))
                        {
                            Interlocked.Increment(ref m_emptyCount);
                            Tools.AppendSql(m_fileName,
                                "\r\n-- ID " + id + ": parsed (" + m_optionName.TrimStart('_') +
                                ", options: " + String.Join(", ", Properties.Settings.Default.checkedList.Cast<String>()) +
                                "), but no SQL generated. Page: " + entity.GetWowheadUrl() + "\r\n");
                        }
                        else
                        {
                            Interlocked.Increment(ref m_sqlCount);
                            Tools.AppendSql(m_fileName, "\r\n" + sql + "\r\n");
                        }
                    }
                    else
                    {
                        Interlocked.Increment(ref m_failedCount);
                        String reason = String.IsNullOrWhiteSpace(entity.LastParseMessage)
                            ? "nothing parsed from Wowhead (unexpected page format)"
                            : entity.LastParseMessage;
                        Tools.AppendSql(m_fileName,
                            "\r\n-- ID " + id + ": " +
                            reason.Replace("\r", " ").Replace("\n", " ") + "\r\n");
                    }
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref m_failedCount);
                    Tools.AppendSql(m_fileName,
                        "\r\n-- ID " + id + ": error: " +
                        ex.Message.Replace("\r", " ").Replace("\n", " ") + "\r\n");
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

            int skipped = m_entityTodoCount - m_parsedEntitiesCount;
            Tools.AppendSql(m_fileName,
                "\r\n-- Summary: " + m_parsedEntitiesCount + " of " + m_entityTodoCount +
                " ID(s) processed, " + m_sqlCount + " with SQL, " +
                m_emptyCount + " empty, " + m_failedCount + " failed" +
                (skipped > 0 ? ", " + skipped + " skipped (stopped)" : "") + ".\r\n");
            m_view.setProgressBar(100);
            m_view.SetWorkDone();
        }

        private void EstimateSecondsTimeLeft()
        {
            int parsed = m_parsedEntitiesCount;
            if (parsed <= 0 || m_entityTodoCount <= 0)
                return;

            Int32 unixTimestamp = Tools.GetUnixTimestamp();
            if ((m_lastEstimateTime + 1) >= unixTimestamp)
                return;
            m_lastEstimateTime = unixTimestamp;

            float elapsedSeconds = Math.Max(0, unixTimestamp - m_timestamp);
            float timeByEntity = elapsedSeconds / parsed;
            float estimatedSecondsLeft = timeByEntity * (m_entityTodoCount - parsed);
            if (estimatedSecondsLeft < 0)
                estimatedSecondsLeft = 0;

            m_view.setProgressBar((int)(100.0 * parsed / m_entityTodoCount));
            m_view.SetTimeLeft((Int32)estimatedSecondsLeft);
        }

        private MainWindow m_view;
        private String m_fileName;
        private String m_optionName;

        private int m_from;
        private int m_to;
        private int m_entityTodoCount;
        private int m_nextIndex;
        private int m_parsedEntitiesCount;
        private int m_sqlCount;
        private int m_emptyCount;
        private int m_failedCount;
        private int m_workersLeft;
        private volatile bool m_cancelled;

        private int m_timestamp;
        private int m_lastEstimateTime;
    }
}
