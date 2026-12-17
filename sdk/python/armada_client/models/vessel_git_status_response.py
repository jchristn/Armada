from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselGitStatusResponse")

_WIRE_NAMES = camel_names(
    "VesselId",
    "CommitsAhead",
    "CommitsBehind",
    "Error",
)


@_attrs_define
class VesselGitStatusResponse:
    """
    Attributes:
        vessel_id (str):
        commits_ahead (int | None | Unset):
        commits_behind (int | None | Unset):
        error (None | str | Unset):
    """

    vessel_id: str
    commits_ahead: int | None | Unset = UNSET
    commits_behind: int | None | Unset = UNSET
    error: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        commits_ahead: int | None | Unset
        if isinstance(self.commits_ahead, Unset):
            commits_ahead = UNSET
        else:
            commits_ahead = self.commits_ahead

        commits_behind: int | None | Unset
        if isinstance(self.commits_behind, Unset):
            commits_behind = UNSET
        else:
            commits_behind = self.commits_behind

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
            }
        )
        if commits_ahead is not UNSET:
            field_dict["CommitsAhead"] = commits_ahead
        if commits_behind is not UNSET:
            field_dict["CommitsBehind"] = commits_behind
        if error is not UNSET:
            field_dict["Error"] = error

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        def _parse_commits_ahead(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        commits_ahead = _parse_commits_ahead(d.pop("CommitsAhead", UNSET))

        def _parse_commits_behind(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        commits_behind = _parse_commits_behind(d.pop("CommitsBehind", UNSET))

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        vessel_git_status_response = cls(
            vessel_id=vessel_id,
            commits_ahead=commits_ahead,
            commits_behind=commits_behind,
            error=error,
        )

        vessel_git_status_response.additional_properties = d
        return vessel_git_status_response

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
