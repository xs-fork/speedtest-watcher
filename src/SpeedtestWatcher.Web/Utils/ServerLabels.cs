using System.Collections.Frozen;
using System.Globalization;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Models.Dtos;

namespace SpeedtestWatcher.Web.Utils;

public static class ServerLabels
{
    private static readonly FrozenDictionary<string, string> _countriesZh = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["China"] = "中国",
        ["Hong Kong"] = "中国香港",
        ["Taiwan"] = "中国台湾",
        ["Macau"] = "中国澳门",
        ["Macao"] = "中国澳门",
        ["Japan"] = "日本",
        ["Singapore"] = "新加坡",
        ["South Korea"] = "韩国",
        ["Korea"] = "韩国",
        ["Republic of Korea"] = "韩国",
        ["United States"] = "美国",
        ["USA"] = "美国",
        ["United Kingdom"] = "英国",
        ["UK"] = "英国",
        ["Germany"] = "德国",
        ["France"] = "法国",
        ["Canada"] = "加拿大",
        ["Australia"] = "澳大利亚",
        ["Netherlands"] = "荷兰",
        ["Russia"] = "俄罗斯",
        ["Russian Federation"] = "俄罗斯",
        ["India"] = "印度",
        ["Malaysia"] = "马来西亚",
        ["Thailand"] = "泰国",
        ["Vietnam"] = "越南",
        ["Viet Nam"] = "越南",
        ["Philippines"] = "菲律宾",
        ["Indonesia"] = "印度尼西亚",
        ["Italy"] = "意大利",
        ["Spain"] = "西班牙",
        ["Switzerland"] = "瑞士",
        ["Sweden"] = "瑞典",
        ["Norway"] = "挪威",
        ["Finland"] = "芬兰",
        ["Denmark"] = "丹麦",
        ["Poland"] = "波兰",
        ["Austria"] = "奥地利",
        ["Belgium"] = "比利时",
        ["Ireland"] = "爱尔兰",
        ["Portugal"] = "葡萄牙",
        ["Czech Republic"] = "捷克",
        ["Czechia"] = "捷克",
        ["Brazil"] = "巴西",
        ["Mexico"] = "墨西哥",
        ["Argentina"] = "阿根廷",
        ["Turkey"] = "土耳其",
        ["Türkiye"] = "土耳其",
        ["United Arab Emirates"] = "阿联酋",
        ["New Zealand"] = "新西兰",
        ["South Africa"] = "南非"
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenDictionary<string, string> _citiesZh = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Beijing"] = "北京",
        ["Shanghai"] = "上海",
        ["Tianjin"] = "天津",
        ["Chongqing"] = "重庆",
        ["Guangzhou"] = "广州",
        ["Shenzhen"] = "深圳",
        ["Nanjing"] = "南京",
        ["Suzhou"] = "苏州",
        ["Wuxi"] = "无锡",
        ["Changzhou"] = "常州",
        ["Nantong"] = "南通",
        ["Yangzhou"] = "扬州",
        ["Xuzhou"] = "徐州",
        ["Zhenjiang"] = "镇江",
        ["Taizhou"] = "泰州",
        ["Lianyungang"] = "连云港",
        ["Huai'an"] = "淮安",
        ["Huaian"] = "淮安",
        ["Yancheng"] = "盐城",
        ["Suqian"] = "宿迁",
        ["Hangzhou"] = "杭州",
        ["Ningbo"] = "宁波",
        ["Wenzhou"] = "温州",
        ["Jiaxing"] = "嘉兴",
        ["Shaoxing"] = "绍兴",
        ["Jinhua"] = "金华",
        ["Chengdu"] = "成都",
        ["Wuhan"] = "武汉",
        ["Xi'an"] = "西安",
        ["Xian"] = "西安",
        ["Zhengzhou"] = "郑州",
        ["Changsha"] = "长沙",
        ["Jinan"] = "济南",
        ["Qingdao"] = "青岛",
        ["Hefei"] = "合肥",
        ["Fuzhou"] = "福州",
        ["Xiamen"] = "厦门",
        ["Quanzhou"] = "泉州",
        ["Nanchang"] = "南昌",
        ["Shenyang"] = "沈阳",
        ["Dalian"] = "大连",
        ["Harbin"] = "哈尔滨",
        ["Changchun"] = "长春",
        ["Kunming"] = "昆明",
        ["Guiyang"] = "贵阳",
        ["Nanning"] = "南宁",
        ["Taiyuan"] = "太原",
        ["Shijiazhuang"] = "石家庄",
        ["Lanzhou"] = "兰州",
        ["Urumqi"] = "乌鲁木齐",
        ["Hohhot"] = "呼和浩特",
        ["Haikou"] = "海口",
        ["Yinchuan"] = "银川",
        ["Xining"] = "西宁",
        ["Lhasa"] = "拉萨",
        ["Dongguan"] = "东莞",
        ["Foshan"] = "佛山",
        ["Zhuhai"] = "珠海",
        ["Hong Kong"] = "香港",
        ["Taipei"] = "台北",
        ["Kaohsiung"] = "高雄",
        ["Taichung"] = "台中",
        ["Macau"] = "澳门",
        ["Tokyo"] = "东京",
        ["Osaka"] = "大阪",
        ["Seoul"] = "首尔",
        ["Singapore"] = "新加坡",
        ["Los Angeles"] = "洛杉矶",
        ["San Jose"] = "圣何塞",
        ["Seattle"] = "西雅图",
        ["New York"] = "纽约",
        ["Chicago"] = "芝加哥",
        ["Dallas"] = "达拉斯",
        ["Frankfurt"] = "法兰克福",
        ["London"] = "伦敦",
        ["Paris"] = "巴黎",
        ["Amsterdam"] = "阿姆斯特丹",
        ["Sydney"] = "悉尼",
        ["Melbourne"] = "墨尔本",
        ["Toronto"] = "多伦多",
        ["Vancouver"] = "温哥华"
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly (string English, string Chinese)[] _sponsorTermsZh =
    [
        ("China Telecom", "中国电信"),
        ("China Unicom", "中国联通"),
        ("China Mobile", "中国移动"),
        ("China Broadnet", "中国广电"),
        ("CERNET", "中国教育网")
    ];

    public static IReadOnlyList<ServerInfo> NearestFirst(IEnumerable<ServerInfo> servers) =>
        servers.OrderBy(server => server.Distance ?? double.MaxValue).ToList();

    public static string For(ServerInfo server)
    {
        var chinese = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        var sponsor = chinese ? TranslateSponsor(server.Sponsor) : server.Sponsor;
        var name = chinese ? TranslateCity(server.Name) : server.Name;
        var country = chinese ? TranslateCountry(server.Country) : server.Country;

        var location = string.Join(", ", new[] { name, country }.Where(part => !string.IsNullOrEmpty(part)));
        var head = !string.IsNullOrEmpty(sponsor)
            ? location.Length == 0 ? sponsor : $"{sponsor} - {location}"
            : location.Length > 0 ? location : server.Host ?? server.Id;

        return server.Distance is { } distance ? $"{head} ({distance.ToString(CultureInfo.InvariantCulture)} km)" : head;
    }

    public static string? DescribeResult(SpeedtestDto test)
    {
        var chinese = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        var provider = InferProvider(test);
        var rawName = !string.IsNullOrWhiteSpace(test.ServerName) ? test.ServerName.Trim() : test.ServerHost?.Trim();
        var serverName = chinese ? TranslateSponsor(TranslateCity(rawName)) : rawName;

        var serverPart = !string.IsNullOrWhiteSpace(serverName)
            ? test.ServerId > 0 ? $"{serverName} (#{test.ServerId.ToString(CultureInfo.InvariantCulture)})" : serverName
            : test.ServerId > 0 ? $"#{test.ServerId.ToString(CultureInfo.InvariantCulture)}" : null;

        if (provider == null) return serverPart;
        if (serverPart == null) return provider;
        return serverPart.StartsWith(provider, StringComparison.OrdinalIgnoreCase) ? serverPart : $"{provider} · {serverPart}";
    }

    private static string? InferProvider(SpeedtestDto test)
    {
        if (!string.IsNullOrWhiteSpace(test.ResultId)) return "Ookla";
        if (test.ServerHost?.Contains("cloudflare", StringComparison.OrdinalIgnoreCase) == true
            || test.ServerName?.Contains("cloudflare", StringComparison.OrdinalIgnoreCase) == true)
            return "Cloudflare";
        if (test.ServerHost?.StartsWith("http", StringComparison.OrdinalIgnoreCase) == true) return "LibreSpeed";
        if (test.ServerId == 0 && !string.IsNullOrWhiteSpace(test.ServerHost) && test.ServerHost == test.ServerName) return "iperf3";
        return null;
    }

    private static string? TranslateCountry(string? country) =>
        country != null && _countriesZh.TryGetValue(country.Trim(), out var translated) ? translated : country;

    private static string? TranslateCity(string? city) =>
        city != null && _citiesZh.TryGetValue(city.Trim(), out var translated) ? translated : city;

    private static string? TranslateSponsor(string? sponsor)
    {
        if (string.IsNullOrWhiteSpace(sponsor)) return sponsor;

        var result = sponsor;
        foreach (var (english, chinese) in _sponsorTermsZh)
            result = result.Replace(english, chinese, StringComparison.OrdinalIgnoreCase);

        return result;
    }
}
