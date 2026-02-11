namespace Orr_rownolegle
{
    public static class FileUtill
    {
        public static async Task<int> CountLinesAsync(string path)
        {
            int count = 0;
            using var reader = new StreamReader(path);

            while (await reader.ReadLineAsync() is not null)
                count++;

            return count;
        }

        public static async Task<List<string>> GetLinesAsync(string path)
        {
            var lines = new List<string>();
            using var reader = new StreamReader(path);

            string? line;
            while ((line = await reader.ReadLineAsync()) is not null)
            {
                lines.Add(line);
            }

            return lines;
        }
    }
}
