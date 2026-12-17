from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.readiness_severity_enum import ReadinessSeverityEnum
from ..models.workflow_input_reference_provider_enum import WorkflowInputReferenceProviderEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="VesselReadinessIssue")

_WIRE_NAMES = camel_names(
    "Code",
    "Severity",
    "Title",
    "Message",
    "RelatedValue",
    "InputProvider",
    "ActionLabel",
    "ActionHref",
)


@_attrs_define
class VesselReadinessIssue:
    """
    Attributes:
        code (str):
        severity (ReadinessSeverityEnum):
        title (str):
        message (str):
        related_value (None | str | Unset):
        input_provider (None | Unset | WorkflowInputReferenceProviderEnum):
        action_label (None | str | Unset):
        action_href (None | str | Unset):
    """

    code: str
    severity: ReadinessSeverityEnum
    title: str
    message: str
    related_value: None | str | Unset = UNSET
    input_provider: None | Unset | WorkflowInputReferenceProviderEnum = UNSET
    action_label: None | str | Unset = UNSET
    action_href: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        code = self.code

        severity = self.severity.value

        title = self.title

        message = self.message

        related_value: None | str | Unset
        if isinstance(self.related_value, Unset):
            related_value = UNSET
        else:
            related_value = self.related_value

        input_provider: None | str | Unset
        if isinstance(self.input_provider, Unset):
            input_provider = UNSET
        elif isinstance(self.input_provider, WorkflowInputReferenceProviderEnum):
            input_provider = self.input_provider.value
        else:
            input_provider = self.input_provider

        action_label: None | str | Unset
        if isinstance(self.action_label, Unset):
            action_label = UNSET
        else:
            action_label = self.action_label

        action_href: None | str | Unset
        if isinstance(self.action_href, Unset):
            action_href = UNSET
        else:
            action_href = self.action_href

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Code": code,
                "Severity": severity,
                "Title": title,
                "Message": message,
            }
        )
        if related_value is not UNSET:
            field_dict["RelatedValue"] = related_value
        if input_provider is not UNSET:
            field_dict["InputProvider"] = input_provider
        if action_label is not UNSET:
            field_dict["ActionLabel"] = action_label
        if action_href is not UNSET:
            field_dict["ActionHref"] = action_href

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        code = d.pop("Code")

        severity = ReadinessSeverityEnum(d.pop("Severity"))

        title = d.pop("Title")

        message = d.pop("Message")

        def _parse_related_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        related_value = _parse_related_value(d.pop("RelatedValue", UNSET))

        def _parse_input_provider(data: object) -> None | Unset | WorkflowInputReferenceProviderEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                input_provider_type_0 = WorkflowInputReferenceProviderEnum(data)

                return input_provider_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkflowInputReferenceProviderEnum, data)

        input_provider = _parse_input_provider(d.pop("InputProvider", UNSET))

        def _parse_action_label(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        action_label = _parse_action_label(d.pop("ActionLabel", UNSET))

        def _parse_action_href(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        action_href = _parse_action_href(d.pop("ActionHref", UNSET))

        vessel_readiness_issue = cls(
            code=code,
            severity=severity,
            title=title,
            message=message,
            related_value=related_value,
            input_provider=input_provider,
            action_label=action_label,
            action_href=action_href,
        )

        vessel_readiness_issue.additional_properties = d
        return vessel_readiness_issue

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
