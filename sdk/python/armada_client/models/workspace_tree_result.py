from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.workspace_tree_entry import WorkspaceTreeEntry


T = TypeVar("T", bound="WorkspaceTreeResult")

_WIRE_NAMES = camel_names(
    "VesselId",
    "RootPath",
    "CurrentPath",
    "Entries",
    "TotalRecords",
    "ParentPath",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class WorkspaceTreeResult:
    """
    Attributes:
        vessel_id (str):
        root_path (str):
        current_path (str):
        entries (list[WorkspaceTreeEntry]):
        total_records (int):
        parent_path (None | str | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    vessel_id: str
    root_path: str
    current_path: str
    entries: list[WorkspaceTreeEntry]
    total_records: int
    parent_path: None | str | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        root_path = self.root_path

        current_path = self.current_path

        entries = []
        for entries_item_data in self.entries:
            entries_item = entries_item_data.to_dict()
            entries.append(entries_item)

        total_records = self.total_records

        parent_path: None | str | Unset
        if isinstance(self.parent_path, Unset):
            parent_path = UNSET
        else:
            parent_path = self.parent_path

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "RootPath": root_path,
                "CurrentPath": current_path,
                "Entries": entries,
                "TotalRecords": total_records,
            }
        )
        if parent_path is not UNSET:
            field_dict["ParentPath"] = parent_path
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.workspace_tree_entry import WorkspaceTreeEntry  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        root_path = d.pop("RootPath")

        current_path = d.pop("CurrentPath")

        entries = []
        _entries = d.pop("Entries")
        for entries_item_data in _entries:
            entries_item = WorkspaceTreeEntry.from_dict(entries_item_data)

            entries.append(entries_item)

        total_records = d.pop("TotalRecords")

        def _parse_parent_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_path = _parse_parent_path(d.pop("ParentPath", UNSET))

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        workspace_tree_result = cls(
            vessel_id=vessel_id,
            root_path=root_path,
            current_path=current_path,
            entries=entries,
            total_records=total_records,
            parent_path=parent_path,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        workspace_tree_result.additional_properties = d
        return workspace_tree_result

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
