from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.account_change_enum import AccountChangeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AccountNotice")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "Email",
    "Change",
    "BySignUpService",
    "Recipients",
    "CreatedUtc",
    "ChangedByUserId",
    "HeldUntilUtc",
    "SentUtc",
)


@_attrs_define
class AccountNotice:
    """
    Attributes:
        id (str):
        tenant_id (str):
        user_id (str):
        email (str):
        change (AccountChangeEnum):
        by_sign_up_service (bool):
        recipients (list[str]):
        created_utc (datetime.datetime):
        changed_by_user_id (None | str | Unset):
        held_until_utc (datetime.datetime | None | Unset):
        sent_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    user_id: str
    email: str
    change: AccountChangeEnum
    by_sign_up_service: bool
    recipients: list[str]
    created_utc: datetime.datetime
    changed_by_user_id: None | str | Unset = UNSET
    held_until_utc: datetime.datetime | None | Unset = UNSET
    sent_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        user_id = self.user_id

        email = self.email

        change = self.change.value

        by_sign_up_service = self.by_sign_up_service

        recipients = self.recipients

        created_utc = utc_text(self.created_utc)

        changed_by_user_id: None | str | Unset
        if isinstance(self.changed_by_user_id, Unset):
            changed_by_user_id = UNSET
        else:
            changed_by_user_id = self.changed_by_user_id

        held_until_utc: None | str | Unset
        if isinstance(self.held_until_utc, Unset):
            held_until_utc = UNSET
        elif isinstance(self.held_until_utc, datetime.datetime):
            held_until_utc = utc_text(self.held_until_utc)
        else:
            held_until_utc = self.held_until_utc

        sent_utc: None | str | Unset
        if isinstance(self.sent_utc, Unset):
            sent_utc = UNSET
        elif isinstance(self.sent_utc, datetime.datetime):
            sent_utc = utc_text(self.sent_utc)
        else:
            sent_utc = self.sent_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "UserId": user_id,
                "Email": email,
                "Change": change,
                "BySignUpService": by_sign_up_service,
                "Recipients": recipients,
                "CreatedUtc": created_utc,
            }
        )
        if changed_by_user_id is not UNSET:
            field_dict["ChangedByUserId"] = changed_by_user_id
        if held_until_utc is not UNSET:
            field_dict["HeldUntilUtc"] = held_until_utc
        if sent_utc is not UNSET:
            field_dict["SentUtc"] = sent_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        user_id = d.pop("UserId")

        email = d.pop("Email")

        change = AccountChangeEnum(d.pop("Change"))

        by_sign_up_service = d.pop("BySignUpService")

        recipients = cast(list[str], d.pop("Recipients"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_changed_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        changed_by_user_id = _parse_changed_by_user_id(d.pop("ChangedByUserId", UNSET))

        def _parse_held_until_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                held_until_utc_type_0 = datetime.datetime.fromisoformat(data)

                return held_until_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        held_until_utc = _parse_held_until_utc(d.pop("HeldUntilUtc", UNSET))

        def _parse_sent_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                sent_utc_type_0 = datetime.datetime.fromisoformat(data)

                return sent_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        sent_utc = _parse_sent_utc(d.pop("SentUtc", UNSET))

        account_notice = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            email=email,
            change=change,
            by_sign_up_service=by_sign_up_service,
            recipients=recipients,
            created_utc=created_utc,
            changed_by_user_id=changed_by_user_id,
            held_until_utc=held_until_utc,
            sent_utc=sent_utc,
        )

        account_notice.additional_properties = d
        return account_notice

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
