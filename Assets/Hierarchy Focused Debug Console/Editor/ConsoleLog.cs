namespace HierarchyFocusedDebugConsole {

    public struct ConsoleLog {

        public int Index;
        public UnityEngine.EntityId EntityId;
        public LogMessageFlags Mode;
        public string Message;
        public string Callstack;
        public string File;
        public int Line;
        public int Column;



        /// <summary>Stores a console entry and its Unity context identifier.</summary>
        public ConsoleLog(int index, UnityEngine.EntityId entityId, LogMessageFlags mode, string message, string callstack, string file, int line, int column) {
            Index = index;
            EntityId = entityId;
            Mode = mode;
            Message = message;
            Callstack = callstack;
            File = file;
            Line = line;
            Column = column;
        }

        

    }

}
