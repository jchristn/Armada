from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.runtime_login_attention_enum import RuntimeLoginAttentionEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.runtime_login_summary import RuntimeLoginSummary


T = TypeVar("T", bound="RuntimeLoginAttentionItem")

_WIRE_NAMES = camel_names(
    "Login",
    "Reason",
    "LoginExpiresUtc",
)


@_attrs_define
class RuntimeLoginAttentionItem:
    """
    Attributes:
        login (RuntimeLoginSummary):
        reason (RuntimeLoginAttentionEnum):
        login_expires_utc (datetime.datetime | None | Unset):
    """

    login: RuntimeLoginSummary
    reason: RuntimeLoginAttentionEnum
    login_expires_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        login = self.login.to_dict()

        reason = self.reason.value

        login_expires_utc: None | str | Unset
        if isinstance(self.login_expires_utc, Unset):
            login_expires_utc = UNSET
        elif isinstance(self.login_expires_utc, datetime.datetime):
            login_expires_utc = utc_text(self.login_expires_utc)
        else:
            login_expires_utc = self.login_expires_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Login": login,
                "Reason": reason,
            }
        )
        if login_expires_utc is not UNSET:
            field_dict["LoginExpiresUtc"] = login_expires_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_summary import RuntimeLoginSummary  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        login = RuntimeLoginSummary.from_dict(d.pop("Login"))

        reason = RuntimeLoginAttentionEnum(d.pop("Reason"))

        def _parse_login_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                login_expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return login_expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        login_expires_utc = _parse_login_expires_utc(d.pop("LoginExpiresUtc", UNSET))

        runtime_login_attention_item = cls(
            login=login,
            reason=reason,
            login_expires_utc=login_expires_utc,
        )

        runtime_login_attention_item.additional_properties = d
        return runtime_login_attention_item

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
