using CyberLabs.Domain;
using CyberLabs.Api;
using CyberLabs.Infrastructure;
using Xunit;
namespace CyberLabs.Tests;
public class FocusTranslationsR10Tests {
 [Fact] public void Legacy_focus_items_default_to_empty_optional_translations(){var item=Json.Read<FocusItem>("{\"title\":\"عنوان\",\"text\":\"شرح\"}");Assert.Equal("",item.TitleEn);Assert.Equal("",item.TextEn);}
 [Fact] public void Optional_authored_translations_roundtrip_without_changing_review_identity(){var item=new FocusItem{Title="عنوان",Text="تفصيل",TitleEn="Title",TextEn="Detail"};var saved=Json.Read<FocusItem>(Json.Write(item));Assert.Equal(item.Id,saved.Id);Assert.Equal("Title",saved.TitleEn);Assert.Equal("Detail",saved.TextEn);}
 [Theory][InlineData("title")][InlineData("text")] public void English_content_obeys_same_length_caps_as_original(string field){var b=new ContentBlock{Kind="Checklist",Title="مراجعة",FocusItems=[new(){Title="نقطة"}]};if(field=="title")b.FocusItems[0].TitleEn=new string('x',401);else b.FocusItems[0].TextEn=new string('x',12001);Assert.NotEmpty(FocusContent.Validate(b,false,"شرح"));}
}
