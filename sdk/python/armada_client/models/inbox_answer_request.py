from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="InboxAnswerRequest")

_WIRE_NAMES = camel_names(
    "Option",
    "Reason",
    "Choice",
    "SeenUtc",
    "ArgumentsBasis",
    "Confirm",
    "ExpiresUtc",
)


@_attrs_define
class InboxAnswerRequest:
    """
    Attributes:
        option (str | Unset):
        reason (None | str | Unset):
        choice (None | str | Unset):
        seen_utc (datetime.datetime | None | Unset):
        arguments_basis (None | str | Unset):
        confirm (bool | Unset):
        expires_utc (datetime.datetime | None | Unset):
    """

    option: str | Unset = UNSET
    reason: None | str | Unset = UNSET
    choice: None | str | Unset = UNSET
    seen_utc: datetime.datetime | None | Unset = UNSET
    arguments_basis: None | str | Unset = UNSET
    confirm: bool | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        option = self.option

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        choice: None | str | Unset
        if isinstance(self.choice, Unset):
            choice = UNSET
        else:
            choice = self.choice

        seen_utc: None | str | Unset
        if isinstance(self.seen_utc, Unset):
            seen_utc = UNSET
        elif isinstance(self.seen_utc, datetime.datetime):
            seen_utc = utc_text(self.seen_utc)
        else:
            seen_utc = self.seen_utc

        arguments_basis: None | str | Unset
        if isinstance(self.arguments_basis, Unset):
            arguments_basis = UNSET
        else:
            arguments_basis = self.arguments_basis

        confirm = self.confirm

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if option is not UNSET:
            field_dict["Option"] = option
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if choice is not UNSET:
            field_dict["Choice"] = choice
        if seen_utc is not UNSET:
            field_dict["SeenUtc"] = seen_utc
        if arguments_basis is not UNSET:
            field_dict["ArgumentsBasis"] = arguments_basis
        if confirm is not UNSET:
            field_dict["Confirm"] = confirm
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        option = d.pop("Option", UNSET)

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_choice(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        choice = _parse_choice(d.pop("Choice", UNSET))

        def _parse_seen_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                seen_utc_type_0 = datetime.datetime.fromisoformat(data)

                return seen_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        seen_utc = _parse_seen_utc(d.pop("SeenUtc", UNSET))

        def _parse_arguments_basis(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        arguments_basis = _parse_arguments_basis(d.pop("ArgumentsBasis", UNSET))

        confirm = d.pop("Confirm", UNSET)

        def _parse_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        expires_utc = _parse_expires_utc(d.pop("ExpiresUtc", UNSET))

        inbox_answer_request = cls(
            option=option,
            reason=reason,
            choice=choice,
            seen_utc=seen_utc,
            arguments_basis=arguments_basis,
            confirm=confirm,
            expires_utc=expires_utc,
        )

        inbox_answer_request.additional_properties = d
        return inbox_answer_request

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
