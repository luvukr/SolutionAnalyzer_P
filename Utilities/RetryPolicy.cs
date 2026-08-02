using System;
using System.Threading.Tasks;

public class RetryPolicy
{
    public static async Task<T> ExecuteWithRetryAsync<T>(
        Func<Task<T>> operation,
        int maxAttempts = 3,
        int delayMs = 1000)
    {
        for (int i = 0; i < maxAttempts; i++)
        {
            try
            {
                return await operation();
            }
            catch (Exception) when (i < maxAttempts - 1)
            {
                await Task.Delay(delayMs * (i + 1));
            }
        }
        return await operation();
    }
}