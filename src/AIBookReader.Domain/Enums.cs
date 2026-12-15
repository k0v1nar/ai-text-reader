namespace AIBookReader.Domain;

public enum UserRole { Admin = 0, Reader = 1 }

public enum SourceFormat { Fb2 = 0, Txt = 1, Epub = 2 }

public enum BookStatus { Draft = 0, Ready = 1, Translating = 2, PartiallyTranslated = 3, Translated = 4, Failed = 5 }

public enum ChapterStatus { Imported = 0, Queued = 1, Processing = 2, Translated = 3, Failed = 4, Canceled = 5 }

public enum ImportStatus { Running = 0, Completed = 1, Failed = 2 }

public enum TranslationStatus { Pending = 0, Queued = 1, Processing = 2, Completed = 3, Failed = 4, Canceled = 5 }

public enum JobState { Queued = 0, InFlight = 1, Done = 2, Dead = 3 }

public enum DownloadMode { Online = 0, Offline = 1, Hybrid = 2 }