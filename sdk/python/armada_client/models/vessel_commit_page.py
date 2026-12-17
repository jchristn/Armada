from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.vessel_commit import VesselCommit


T = TypeVar("T", bound="VesselCommitPage")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Branch",
    "Commits",
    "NextCursor",
    "Error",
)


@_attrs_define
class VesselCommitPage:
    """
    Attributes:
        vessel_id (str):
        branch (str):
        commits (list[VesselCommit]):
        next_cursor (None | str | Unset):
        error (None | str | Unset):
    """

    vessel_id: str
    branch: str
    commits: list[VesselCommit]
    next_cursor: None | str | Unset = UNSET
    error: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        branch = self.branch

        commits = []
        for commits_item_data in self.commits:
            commits_item = commits_item_data.to_dict()
            commits.append(commits_item)

        next_cursor: None | str | Unset
        if isinstance(self.next_cursor, Unset):
            next_cursor = UNSET
        else:
            next_cursor = self.next_cursor

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "Branch": branch,
                "Commits": commits,
            }
        )
        if next_cursor is not UNSET:
            field_dict["NextCursor"] = next_cursor
        if error is not UNSET:
            field_dict["Error"] = error

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.vessel_commit import VesselCommit  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        branch = d.pop("Branch")

        commits = []
        _commits = d.pop("Commits")
        for commits_item_data in _commits:
            commits_item = VesselCommit.from_dict(commits_item_data)

            commits.append(commits_item)

        def _parse_next_cursor(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        next_cursor = _parse_next_cursor(d.pop("NextCursor", UNSET))

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        vessel_commit_page = cls(
            vessel_id=vessel_id,
            branch=branch,
            commits=commits,
            next_cursor=next_cursor,
            error=error,
        )

        vessel_commit_page.additional_properties = d
        return vessel_commit_page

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
