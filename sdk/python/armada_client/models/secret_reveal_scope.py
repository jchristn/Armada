from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="SecretRevealScope")

_WIRE_NAMES = camel_names(
    "CredentialId",
    "SecretId",
    "TenantId",
    "ScopedByUserId",
    "ScopedUtc",
    "Suspended",
    "LastRevealedUtc",
)


@_attrs_define
class SecretRevealScope:
    """
    Attributes:
        credential_id (str):
        secret_id (str):
        tenant_id (str):
        scoped_by_user_id (str):
        scoped_utc (datetime.datetime):
        suspended (bool):
        last_revealed_utc (datetime.datetime | None | Unset):
    """

    credential_id: str
    secret_id: str
    tenant_id: str
    scoped_by_user_id: str
    scoped_utc: datetime.datetime
    suspended: bool
    last_revealed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        credential_id = self.credential_id

        secret_id = self.secret_id

        tenant_id = self.tenant_id

        scoped_by_user_id = self.scoped_by_user_id

        scoped_utc = utc_text(self.scoped_utc)

        suspended = self.suspended

        last_revealed_utc: None | str | Unset
        if isinstance(self.last_revealed_utc, Unset):
            last_revealed_utc = UNSET
        elif isinstance(self.last_revealed_utc, datetime.datetime):
            last_revealed_utc = utc_text(self.last_revealed_utc)
        else:
            last_revealed_utc = self.last_revealed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CredentialId": credential_id,
                "SecretId": secret_id,
                "TenantId": tenant_id,
                "ScopedByUserId": scoped_by_user_id,
                "ScopedUtc": scoped_utc,
                "Suspended": suspended,
            }
        )
        if last_revealed_utc is not UNSET:
            field_dict["LastRevealedUtc"] = last_revealed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        credential_id = d.pop("CredentialId")

        secret_id = d.pop("SecretId")

        tenant_id = d.pop("TenantId")

        scoped_by_user_id = d.pop("ScopedByUserId")

        scoped_utc = datetime.datetime.fromisoformat(d.pop("ScopedUtc"))

        suspended = d.pop("Suspended")

        def _parse_last_revealed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_revealed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_revealed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_revealed_utc = _parse_last_revealed_utc(d.pop("LastRevealedUtc", UNSET))

        secret_reveal_scope = cls(
            credential_id=credential_id,
            secret_id=secret_id,
            tenant_id=tenant_id,
            scoped_by_user_id=scoped_by_user_id,
            scoped_utc=scoped_utc,
            suspended=suspended,
            last_revealed_utc=last_revealed_utc,
        )

        secret_reveal_scope.additional_properties = d
        return secret_reveal_scope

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
