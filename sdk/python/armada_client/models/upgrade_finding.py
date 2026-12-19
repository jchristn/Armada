from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.upgrade_finding_kind_enum import UpgradeFindingKindEnum
from ..models.upgrade_finding_severity_enum import UpgradeFindingSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.upgrade_finding_message_params_type_0 import UpgradeFindingMessageParamsType0


T = TypeVar("T", bound="UpgradeFinding")

_WIRE_NAMES = camel_names(
    "Kind",
    "Severity",
    "Subject",
    "Message",
    "Count",
    "SubjectKey",
    "MessageKey",
    "MessageParams",
)


@_attrs_define
class UpgradeFinding:
    """
    Attributes:
        kind (UpgradeFindingKindEnum):
        severity (UpgradeFindingSeverityEnum):
        subject (str):
        message (str):
        count (int):
        subject_key (None | str | Unset):
        message_key (None | str | Unset):
        message_params (None | Unset | UpgradeFindingMessageParamsType0):
    """

    kind: UpgradeFindingKindEnum
    severity: UpgradeFindingSeverityEnum
    subject: str
    message: str
    count: int
    subject_key: None | str | Unset = UNSET
    message_key: None | str | Unset = UNSET
    message_params: None | Unset | UpgradeFindingMessageParamsType0 = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.upgrade_finding_message_params_type_0 import UpgradeFindingMessageParamsType0  # noqa: PLC0415

        kind = self.kind.value

        severity = self.severity.value

        subject = self.subject

        message = self.message

        count = self.count

        subject_key: None | str | Unset
        if isinstance(self.subject_key, Unset):
            subject_key = UNSET
        else:
            subject_key = self.subject_key

        message_key: None | str | Unset
        if isinstance(self.message_key, Unset):
            message_key = UNSET
        else:
            message_key = self.message_key

        message_params: dict[str, Any] | None | Unset
        if isinstance(self.message_params, Unset):
            message_params = UNSET
        elif isinstance(self.message_params, UpgradeFindingMessageParamsType0):
            message_params = self.message_params.to_dict()
        else:
            message_params = self.message_params

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Severity": severity,
                "Subject": subject,
                "Message": message,
                "Count": count,
            }
        )
        if subject_key is not UNSET:
            field_dict["SubjectKey"] = subject_key
        if message_key is not UNSET:
            field_dict["MessageKey"] = message_key
        if message_params is not UNSET:
            field_dict["MessageParams"] = message_params

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.upgrade_finding_message_params_type_0 import UpgradeFindingMessageParamsType0  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = UpgradeFindingKindEnum(d.pop("Kind"))

        severity = UpgradeFindingSeverityEnum(d.pop("Severity"))

        subject = d.pop("Subject")

        message = d.pop("Message")

        count = d.pop("Count")

        def _parse_subject_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject_key = _parse_subject_key(d.pop("SubjectKey", UNSET))

        def _parse_message_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_key = _parse_message_key(d.pop("MessageKey", UNSET))

        def _parse_message_params(data: object) -> None | Unset | UpgradeFindingMessageParamsType0:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                message_params_type_0 = UpgradeFindingMessageParamsType0.from_dict(data)

                return message_params_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UpgradeFindingMessageParamsType0, data)

        message_params = _parse_message_params(d.pop("MessageParams", UNSET))

        upgrade_finding = cls(
            kind=kind,
            severity=severity,
            subject=subject,
            message=message,
            count=count,
            subject_key=subject_key,
            message_key=message_key,
            message_params=message_params,
        )

        upgrade_finding.additional_properties = d
        return upgrade_finding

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
