from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.workspace_search_match import WorkspaceSearchMatch


T = TypeVar("T", bound="WorkspaceSearchResult")

_WIRE_NAMES = camel_names(
    "Query",
    "TotalMatches",
    "Truncated",
    "Matches",
)


@_attrs_define
class WorkspaceSearchResult:
    """
    Attributes:
        query (str):
        total_matches (int):
        truncated (bool):
        matches (list[WorkspaceSearchMatch]):
    """

    query: str
    total_matches: int
    truncated: bool
    matches: list[WorkspaceSearchMatch]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        query = self.query

        total_matches = self.total_matches

        truncated = self.truncated

        matches = []
        for matches_item_data in self.matches:
            matches_item = matches_item_data.to_dict()
            matches.append(matches_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Query": query,
                "TotalMatches": total_matches,
                "Truncated": truncated,
                "Matches": matches,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.workspace_search_match import WorkspaceSearchMatch  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        query = d.pop("Query")

        total_matches = d.pop("TotalMatches")

        truncated = d.pop("Truncated")

        matches = []
        _matches = d.pop("Matches")
        for matches_item_data in _matches:
            matches_item = WorkspaceSearchMatch.from_dict(matches_item_data)

            matches.append(matches_item)

        workspace_search_result = cls(
            query=query,
            total_matches=total_matches,
            truncated=truncated,
            matches=matches,
        )

        workspace_search_result.additional_properties = d
        return workspace_search_result

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
