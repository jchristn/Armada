from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.failure_cause_enum import FailureCauseEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxClassification")

_WIRE_NAMES = camel_names(
    "SuspectedCause",
    "Kind",
    "RawReason",
    "CauseRuleId",
    "IsRecoverable",
    "IsTransient",
)


@_attrs_define
class BlackBoxClassification:
    """
    Attributes:
        suspected_cause (FailureCauseEnum):
        kind (MissionFailureKindEnum | None | Unset):
        raw_reason (None | str | Unset):
        cause_rule_id (None | str | Unset):
        is_recoverable (bool | None | Unset):
        is_transient (bool | None | Unset):
    """

    suspected_cause: FailureCauseEnum
    kind: MissionFailureKindEnum | None | Unset = UNSET
    raw_reason: None | str | Unset = UNSET
    cause_rule_id: None | str | Unset = UNSET
    is_recoverable: bool | None | Unset = UNSET
    is_transient: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        suspected_cause = self.suspected_cause.value

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, MissionFailureKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        raw_reason: None | str | Unset
        if isinstance(self.raw_reason, Unset):
            raw_reason = UNSET
        else:
            raw_reason = self.raw_reason

        cause_rule_id: None | str | Unset
        if isinstance(self.cause_rule_id, Unset):
            cause_rule_id = UNSET
        else:
            cause_rule_id = self.cause_rule_id

        is_recoverable: bool | None | Unset
        if isinstance(self.is_recoverable, Unset):
            is_recoverable = UNSET
        else:
            is_recoverable = self.is_recoverable

        is_transient: bool | None | Unset
        if isinstance(self.is_transient, Unset):
            is_transient = UNSET
        else:
            is_transient = self.is_transient

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SuspectedCause": suspected_cause,
            }
        )
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if raw_reason is not UNSET:
            field_dict["RawReason"] = raw_reason
        if cause_rule_id is not UNSET:
            field_dict["CauseRuleId"] = cause_rule_id
        if is_recoverable is not UNSET:
            field_dict["IsRecoverable"] = is_recoverable
        if is_transient is not UNSET:
            field_dict["IsTransient"] = is_transient

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        suspected_cause = FailureCauseEnum(d.pop("SuspectedCause"))

        def _parse_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = MissionFailureKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_raw_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        raw_reason = _parse_raw_reason(d.pop("RawReason", UNSET))

        def _parse_cause_rule_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cause_rule_id = _parse_cause_rule_id(d.pop("CauseRuleId", UNSET))

        def _parse_is_recoverable(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        is_recoverable = _parse_is_recoverable(d.pop("IsRecoverable", UNSET))

        def _parse_is_transient(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        is_transient = _parse_is_transient(d.pop("IsTransient", UNSET))

        black_box_classification = cls(
            suspected_cause=suspected_cause,
            kind=kind,
            raw_reason=raw_reason,
            cause_rule_id=cause_rule_id,
            is_recoverable=is_recoverable,
            is_transient=is_transient,
        )

        black_box_classification.additional_properties = d
        return black_box_classification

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
