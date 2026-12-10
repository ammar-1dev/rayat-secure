using CyberLabs.Domain;
using CyberLabs.Api;
using CyberLabs.Infrastructure;
namespace CyberLabs.Tests;
public class FocusContentTests {
 static ContentBlock Block(string kind="Checklist")=>new(){Kind=kind,Title="مراجعة",Text="شرح",FocusItems=kind=="Callout"?[]:[new(){Title="نقطة",Text="تفسير"}]};
 static string[] Errors(ContentBlock b,bool publish=true)=>ContentRules.Validate(new(){Kind="Mixed"},new(){Modules=[new(){Sections=[new(){Type="Explanation",Blocks=[b]}]}]},publish).ToArray();
 [Theory][InlineData("Checklist")][InlineData("Steps")][InlineData("Reveal")][InlineData("Accordion")][InlineData("Callout")]public void Focus_kinds_accept_teaching_content(string kind){Assert.Empty(Errors(Block(kind)));}
 [Theory][InlineData("Checklist")][InlineData("Steps")][InlineData("Reveal")][InlineData("Accordion")][InlineData("Callout")]public void Focus_cannot_award_points_even_in_draft(string kind){var b=Block(kind);b.Points=1;Assert.Contains(Errors(b,false),x=>x.Contains("لا تمنح نقاطًا"));}
 [Fact]public void Media_is_not_allowed(){var b=Block();b.AssetId=Guid.NewGuid();Assert.NotEmpty(Errors(b,false));}
 [Fact]public void Duplicate_focus_ids_are_rejected(){var b=Block();b.FocusItems.Add(b.FocusItems[0]);Assert.NotEmpty(Errors(b,false));}
 [Fact]public void Focus_ids_cannot_shadow_block_ids(){var b=Block();b.FocusItems[0].Id=b.Id;Assert.Contains(Errors(b,false),x=>x.Contains("فريدة"));}
 [Fact]public void Empty_focus_ids_are_rejected(){var b=Block();b.FocusItems[0].Id=Guid.Empty;Assert.NotEmpty(Errors(b,false));}
 [Fact]public void Limit_is_twenty_items(){var b=Block();b.FocusItems=Enumerable.Range(0,21).Select(_=>new FocusItem{Title="نقطة"}).ToList();Assert.NotEmpty(Errors(b,false));}
 [Fact]public void Unknown_tone_and_kind_rejected(){var b=Block();b.Tone="Invalid";Assert.NotEmpty(Errors(b,false));b=Block("Unknown");Assert.NotEmpty(Errors(b,false));}
 [Fact]public void Long_title_and_body_rejected(){var b=Block();b.FocusItems[0].Title=new string('a',401);Assert.NotEmpty(Errors(b,false));b=Block();b.FocusItems[0].Text=new string('a',12001);Assert.NotEmpty(Errors(b,false));}
 [Theory][InlineData("Steps")][InlineData("Reveal")][InlineData("Accordion")]public void Details_required_on_publish_but_drafts_allowed(string kind){var b=Block(kind);b.FocusItems[0].Text="";Assert.Empty(Errors(b,false));Assert.NotEmpty(Errors(b));}
 [Fact]public void Checklist_detail_is_optional(){var b=Block();b.FocusItems[0].Text="";Assert.Empty(Errors(b));}
 [Fact]public void Callout_needs_meaningful_rich_body(){var b=Block("Callout");b.Text="RayatSecureRT1:[{\"runs\":[]}]";Assert.NotEmpty(Errors(b));}
 [Fact]public void Callout_does_not_hide_unused_items(){var b=Block("Callout");b.FocusItems=[new(){Title="hidden"}];Assert.NotEmpty(Errors(b,false));}
 [Fact]public void Old_json_defaults_do_not_change_the_original_payload(){const string text="{\"id\":\"72345678-1234-1234-1234-123456789012\",\"kind\":\"Text\",\"text\":\"old text\",\"points\":10}";var b=Json.Read<ContentBlock>(text);Assert.Empty(b.FocusItems);Assert.Equal("Note",b.Tone);Assert.Equal(10,b.Points);Assert.Equal("old text",b.Text);}
 [Fact]public void Public_and_review_project_focus_but_not_assessment_answers(){var b=Block("Reveal");var s=new Section{Blocks=[b],Practice=[new(){Text="practice",AnswerHashes=["private-hash"]}],Clarifications=[new(){Question="question",Answer="private-clarification"}]};var d=new Definition{Modules=[new(){Sections=[s]}]};foreach(var json in new[]{Json.Write(PlayEndpoints.PublicSection(s)),Json.Write(ReviewQueries.ReadOnly(d))}){Assert.Contains("focusItems",json);Assert.Contains("تفسير",System.Text.RegularExpressions.Regex.Unescape(json));Assert.DoesNotContain("private-hash",json);Assert.DoesNotContain("private-clarification",json);}}
}
