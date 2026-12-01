using System;
using UnityEngine;

namespace KubGU.ThreeD {
    internal sealed class StoryBeat {
        public readonly string Speaker, Place, Line, Action;

        public StoryBeat(string speaker, string place, string line, string action) {
            Speaker = speaker;
            Place = place;
            Line = line;
            Action = action;
        }
    }

    internal static class CampusStory {
        public static readonly string[] FieldNotes = {
            "На старом расписании остался номер 203.",
            "Кто-то обвёл новую аудиторию: 101.",
            "На полях: стек похож на стопку книг.",
            "У первой клумбы встречаются после пары.",
            "На черновике формула f(n) = g(n) + h(n).",
            "Двоичный поиск отбрасывает половину.",
            "Конспект из библиотеки вернули в срок.",
            "На стенде записка: ходите спокойным шагом.",
            "Билет в папке оказался прошлогодним.",
            "Очередь отдаёт первый добавленный элемент.",
            "В журнале исправили время пересдачи.",
            "Таня ждёт у выхода после экзамена."
        };
        public static readonly StoryBeat[] Beats = {
            new StoryBeat("Таня · сообщение", "Последняя пересдача",
                "Тебе уже поставили «неявку». В чат попало старое расписание, а пересдачу перенесли в 101-ю. Преподаватель согласился подождать ещё минуту с небольшим. Если хочешь, я напомню главное из конспекта, пока ты у входа.",
                "Повторить с Таней · 18 с"),
            new StoryBeat("Преподаватель", "Аудитория 101",
                "Проходите, выбирайте билет по основам компьютерной графики. Автомат отменён, зато у каждого есть шанс на пятёрку.",
                "Сесть за парту")
        };
    }

    /// <summary>Save at the start and at the classroom entrance.</summary>
    [Serializable]
    internal sealed class CampusCheckpoint {
        const string Key = "KubGU.3D.Checkpoint.v2";

        public int Stage;
        public int Score;
        public float Remaining;
        public int Lives;
        public int Collected;
        public bool Studied;
        public bool AfterExam;
        public ExamResult PassedExam;

        public static CampusCheckpoint Load() {
            if (!PlayerPrefs.HasKey(Key)) return null;
            try {
                var saved = JsonUtility.FromJson<CampusCheckpoint>(PlayerPrefs.GetString(Key));
                if (saved == null || saved.Stage < 0 || saved.Stage >= CampusStory.Beats.Length ||
                    saved.Score < 0 || saved.Lives < 1 || saved.Lives > 3 ||
                    !(saved.Remaining > 0 && saved.Remaining <= CampusAdventure.CampusTimeLimit) ||
                    (saved.AfterExam && (saved.Stage != CampusAdventure.Objectives.Length || !saved.PassedExam.Won))) return null;
                return saved;
            } catch (ArgumentException) {
                return null;
            }
        }

        public void Save() {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static void Clear() {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}

