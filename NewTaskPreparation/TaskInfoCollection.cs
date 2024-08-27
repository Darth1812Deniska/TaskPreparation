using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace NewTaskPreparation
{
    public class TaskInfoCollection : ObservableCollection<TaskInfo>
    {
        public TaskInfoCollection()
        {
        }

        public TaskInfoCollection(List<TaskInfo> infos)
        {
            base.Clear();
            infos.ForEach(info => base.Add(info));
        }

        public new void Add(TaskInfo taskInfo)
        {
            //base.Items.ToList().ForEach(i=> i.TaskState=TaskState.Stopted);
            base.Add(taskInfo);
        }

        public List<TaskInfo> TodayTasks => GetTodayTasks();

        private List<TaskInfo> GetTodayTasks()
        {
            return base.Items
                .Where(x => x.LastEditDateTime.Date == DateTime.Today || x.TaskState == TaskState.Started)
                .ToList();
        }

        public List<TaskInfo> GetTasksByDate(DateTime date)
        {
            var result = Items.Where(task => task.AllChangingDateTimes.Select(x => x.Date).Contains(date)).ToList();
            return result;
        }

        public List<TaskInfo> ActiveTasks => GetActiveTasks();

        private List<TaskInfo> GetActiveTasks()
        {
            return base.Items.Where(x => x.TaskState == TaskState.Started).ToList();
        }
    }
}