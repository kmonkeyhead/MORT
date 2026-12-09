using System;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MORT.Service.Gemini
{
    public class GeminiConfigMaker
    {
        public List<GeminiConfigModel> GeminiConfigModels { get; } = new();
        public GeminiConfigMaker()
        {
            InitalizeModels();
        }

        private void InitalizeModels()
        {
            GeminiConfigModels.Clear();
            GeminiConfigModels.Add(new GeminiConfigModel(GeminiVersionType.Gemini3x, "gemini-3.1-flash-lite", false));
            GeminiConfigModels.Add(new GeminiConfigModel(GeminiVersionType.Gemini3x, "gemini-3.5-flash-lite", false));
            GeminiConfigModels.Add(new GeminiConfigModel(GeminiVersionType.Gemini3x, "gemini-3.8-flash", false));
            GeminiConfigModels.Add(new GeminiConfigModel(GeminiVersionType.Gemini3x, "gemini-3.6-flash", false));
            GeminiConfigModels.Add(new GeminiConfigModel(GeminiVersionType.Gemini3x, "gemini-3.5-flash", false));        
            GeminiConfigModels.Add(new GeminiConfigModel(GeminiVersionType.Gemini3x, "gemini-3.1-pro-preview", true));
            GeminiConfigModels.Add(new GeminiConfigModel(GeminiVersionType.Gemini3x, "gemini-4-hydrogen", false));
            GeminiConfigModels.Add(new GeminiConfigModel(GeminiVersionType.Gemini3x, "gemini-4-neon", false));
            GeminiConfigModels.Add(new GeminiConfigModel(GeminiVersionType.Other, "custom", false));
        }

        public object CreateRequestBody(string modelName, string command, string requestText)
        {
            var cfg = GeminiConfigModels.First(r => r.ModelName == modelName);
            return CreateRequestBody(cfg, command, requestText);
        }

        public object CreateCustomRequestBody(string modelName, string command, string requestText)
        {
            bool isPro = modelName.Contains("pro", StringComparison.OrdinalIgnoreCase);

            var cfg = new GeminiConfigModel(GeminiVersionType.Gemini3x, modelName, isPro);

            return CreateRequestBody(cfg, command, requestText);
        }

        public object CreateRequestBody(GeminiConfigModel cfg, string command, string requestText)
        {
            if(cfg == null) throw new ArgumentNullException(nameof(cfg));

            var geminiPreset = AdvencedOptionManager.GeminiPreset;
            float temperatureValue = geminiPreset.TemperatureValue / 100.0f;
            int outputTokenLimit = geminiPreset.TokenLimitValue;

            var safetySettingsParms = new[]
{
                new { category = "HARM_CATEGORY_HARASSMENT", threshold = "BLOCK_NONE" },
                new { category = "HARM_CATEGORY_HATE_SPEECH", threshold = "BLOCK_NONE" },
                new { category = "HARM_CATEGORY_SEXUALLY_EXPLICIT", threshold = "BLOCK_NONE" },
                new { category = "HARM_CATEGORY_DANGEROUS_CONTENT", threshold = "BLOCK_NONE" },
                new { category = "HARM_CATEGORY_CIVIC_INTEGRITY", threshold = "BLOCK_NONE" } // 선거/정치 관련 제한 완화
            };

            var systemInstruction = new
            {
                parts = new[] { new { text = command } }
            };


            if(cfg.VersionType == GeminiVersionType.Gemini3x)
            {
                var requestBody = new
                {
                    system_instruction = systemInstruction,
                    contents = new[]
                    {
                        new { role = "user", parts = new[] { new { text = requestText } } }
                    },
                    safetySettings = safetySettingsParms,
                    generationConfig = new
                    {
                        thinkingConfig = CreateThinkingConfigFor3x(geminiPreset.ThinkingBudgetValue, cfg),
                        temperature = temperatureValue,
                        maxOutputTokens = outputTokenLimit
                    }
                };
                return requestBody;
            }
            else
            {
                throw new NotSupportedException($"Unsupported GeminiVersionType: {cfg.VersionType}");
            }
        }

        private object CreateThinkingConfigFor3x(int rawThinking, GeminiConfigModel cfg)
        {
            // 0 - 기본값 모두 high다

            string thinkingLevel = rawThinking switch
            {
                0 => "HIGH",
                1 => cfg.Pro || cfg.ModelName.Equals("gemini-3.8-flash", StringComparison.OrdinalIgnoreCase)
                    || cfg.ModelName.StartsWith("gemini-4-", StringComparison.OrdinalIgnoreCase) ? "LOW" : "MINIMAL",
                2 => cfg.Pro ? "LOW" : "MEDIUM",
                3 => "HIGH",
                4 => "LOW",
                _ => throw new ArgumentOutOfRangeException(nameof(rawThinking), $"Unexpected thinking level: {rawThinking}")
            };


            return new { thinkingLevel = thinkingLevel, include_thoughts = false };
        }


    }


}
