using CyberLabs.Api;
using Xunit;

namespace CyberLabs.Tests;
public class CatalogPaginationTests {
 [Fact] public void Eight_item_pages_show_remaining_ninth_lab() {
  var items=Enumerable.Range(1,9).ToArray();
  var first=CatalogEndpoints.CatalogPaging(1,8);var second=CatalogEndpoints.CatalogPaging(2,8);
  Assert.Equal(Enumerable.Range(1,8),items.Skip(first.Offset).Take(first.Size));
  Assert.Equal(new[]{9},items.Skip(second.Offset).Take(second.Size));
 }
 [Fact] public void Default_size_remains_twelve_for_existing_callers() {
  var p=CatalogEndpoints.CatalogPaging(2,null);Assert.Equal(12,p.Size);Assert.Equal(12,p.Offset);
 }
 [Fact] public void Page_and_size_are_bounded() {
  var low=CatalogEndpoints.CatalogPaging(-5,0);Assert.Equal(1,low.Page);Assert.Equal(1,low.Size);Assert.Equal(0,low.Offset);
  var high=CatalogEndpoints.CatalogPaging(int.MaxValue,int.MaxValue);Assert.Equal(100000,high.Page);Assert.Equal(100,high.Size);Assert.Equal(9999900,high.Offset);
 }
}
