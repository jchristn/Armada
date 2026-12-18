from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.finding_disposition_enum import FindingDispositionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FindingDisposeRequest")

_WIRE_NAMES = camel_names(
    "Disposition",
    "Reason",
    "CommitHash",
    "ObjectiveId",
    "DuplicateOfFindingId",
)


@_attrs_define
class FindingDisposeRequest:
    """
    Attributes:
        disposition (FindingDispositionEnum | None | Unset):
        reason (None | str | Unset):
        commit_hash (None | str | Unset):
        objective_id (None | str | Unset):
        duplicate_of_finding_id (None | str | Unset):
    """

    disposition: FindingDispositionEnum | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    duplicate_of_finding_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        disposition: None | str | Unset
        if isinstance(self.disposition, Unset):
            disposition = UNSET
        elif isinstance(self.disposition, FindingDispositionEnum):
            disposition = self.disposition.value
        else:
            disposition = self.disposition

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        duplicate_of_finding_id: None | str | Unset
        if isinstance(self.duplicate_of_finding_id, Unset):
            duplicate_of_finding_id = UNSET
        else:
            duplicate_of_finding_id = self.duplicate_of_finding_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if disposition is not UNSET:
            field_dict["Disposition"] = disposition
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if duplicate_of_finding_id is not UNSET:
            field_dict["DuplicateOfFindingId"] = duplicate_of_finding_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_disposition(data: object) -> FindingDispositionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                disposition_type_0 = FindingDispositionEnum(data)

                return disposition_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FindingDispositionEnum | None | Unset, data)

        disposition = _parse_disposition(d.pop("Disposition", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

        def _parse_duplicate_of_finding_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        duplicate_of_finding_id = _parse_duplicate_of_finding_id(d.pop("DuplicateOfFindingId", UNSET))

        finding_dispose_request = cls(
            disposition=disposition,
            reason=reason,
            commit_hash=commit_hash,
            objective_id=objective_id,
            duplicate_of_finding_id=duplicate_of_finding_id,
        )

        finding_dispose_request.additional_properties = d
        return finding_dispose_request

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
