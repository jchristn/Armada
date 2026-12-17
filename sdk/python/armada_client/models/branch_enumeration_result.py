from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.branch_info import BranchInfo


T = TypeVar("T", bound="BranchEnumerationResult")

_WIRE_NAMES = camel_names(
    "VesselId",
    "DefaultBranch",
    "Success",
    "TotalRecords",
    "Objects",
    "TotalMs",
    "Error",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class BranchEnumerationResult:
    """
    Attributes:
        vessel_id (str):
        default_branch (str):
        success (bool):
        total_records (int):
        objects (list[BranchInfo]):
        total_ms (float):
        error (None | str | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    vessel_id: str
    default_branch: str
    success: bool
    total_records: int
    objects: list[BranchInfo]
    total_ms: float
    error: None | str | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        default_branch = self.default_branch

        success = self.success

        total_records = self.total_records

        objects = []
        for objects_item_data in self.objects:
            objects_item = objects_item_data.to_dict()
            objects.append(objects_item)

        total_ms = self.total_ms

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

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
                "DefaultBranch": default_branch,
                "Success": success,
                "TotalRecords": total_records,
                "Objects": objects,
                "TotalMs": total_ms,
            }
        )
        if error is not UNSET:
            field_dict["Error"] = error
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.branch_info import BranchInfo  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        default_branch = d.pop("DefaultBranch")

        success = d.pop("Success")

        total_records = d.pop("TotalRecords")

        objects = []
        _objects = d.pop("Objects")
        for objects_item_data in _objects:
            objects_item = BranchInfo.from_dict(objects_item_data)

            objects.append(objects_item)

        total_ms = d.pop("TotalMs")

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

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

        branch_enumeration_result = cls(
            vessel_id=vessel_id,
            default_branch=default_branch,
            success=success,
            total_records=total_records,
            objects=objects,
            total_ms=total_ms,
            error=error,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        branch_enumeration_result.additional_properties = d
        return branch_enumeration_result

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
