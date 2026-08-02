using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tiktoken;

namespace SolutionAnalyzer.Utilities
{
    public static class TokenCounter
    {
        public static int CountTokens(string text, string modelName = "gpt-3.5-turbo")
        {
            var encoder = new Tiktoken.Encoder(ModelToEncoding.TryFor(modelName));


            // Encode the text and count tokens
            var tokens = encoder.CountTokens(text);
            return tokens;
        }
    }
}
