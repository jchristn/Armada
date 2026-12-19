from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.a2a_signing_key_state_enum import A2ASigningKeyStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="A2ASigningKey")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Algorithm",
    "PublicJwk",
    "State",
    "CreatedUtc",
    "SecretId",
    "CreatedByUserId",
    "RetiredUtc",
    "ValidUntilUtc",
)


@_attrs_define
class A2ASigningKey:
    """
    Attributes:
        id (str):
        tenant_id (str):
        algorithm (str):
        public_jwk (str):
        state (A2ASigningKeyStateEnum):
        created_utc (datetime.datetime):
        secret_id (None | str | Unset):
        created_by_user_id (None | str | Unset):
        retired_utc (datetime.datetime | None | Unset):
        valid_until_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    algorithm: str
    public_jwk: str
    state: A2ASigningKeyStateEnum
    created_utc: datetime.datetime
    secret_id: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    retired_utc: datetime.datetime | None | Unset = UNSET
    valid_until_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        algorithm = self.algorithm

        public_jwk = self.public_jwk

        state = self.state.value

        created_utc = utc_text(self.created_utc)

        secret_id: None | str | Unset
        if isinstance(self.secret_id, Unset):
            secret_id = UNSET
        else:
            secret_id = self.secret_id

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        retired_utc: None | str | Unset
        if isinstance(self.retired_utc, Unset):
            retired_utc = UNSET
        elif isinstance(self.retired_utc, datetime.datetime):
            retired_utc = utc_text(self.retired_utc)
        else:
            retired_utc = self.retired_utc

        valid_until_utc: None | str | Unset
        if isinstance(self.valid_until_utc, Unset):
            valid_until_utc = UNSET
        elif isinstance(self.valid_until_utc, datetime.datetime):
            valid_until_utc = utc_text(self.valid_until_utc)
        else:
            valid_until_utc = self.valid_until_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Algorithm": algorithm,
                "PublicJwk": public_jwk,
                "State": state,
                "CreatedUtc": created_utc,
            }
        )
        if secret_id is not UNSET:
            field_dict["SecretId"] = secret_id
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id
        if retired_utc is not UNSET:
            field_dict["RetiredUtc"] = retired_utc
        if valid_until_utc is not UNSET:
            field_dict["ValidUntilUtc"] = valid_until_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        algorithm = d.pop("Algorithm")

        public_jwk = d.pop("PublicJwk")

        state = A2ASigningKeyStateEnum(d.pop("State"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_secret_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        secret_id = _parse_secret_id(d.pop("SecretId", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        def _parse_retired_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                retired_utc_type_0 = datetime.datetime.fromisoformat(data)

                return retired_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        retired_utc = _parse_retired_utc(d.pop("RetiredUtc", UNSET))

        def _parse_valid_until_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                valid_until_utc_type_0 = datetime.datetime.fromisoformat(data)

                return valid_until_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        valid_until_utc = _parse_valid_until_utc(d.pop("ValidUntilUtc", UNSET))

        a2a_signing_key = cls(
            id=id,
            tenant_id=tenant_id,
            algorithm=algorithm,
            public_jwk=public_jwk,
            state=state,
            created_utc=created_utc,
            secret_id=secret_id,
            created_by_user_id=created_by_user_id,
            retired_utc=retired_utc,
            valid_until_utc=valid_until_utc,
        )

        a2a_signing_key.additional_properties = d
        return a2a_signing_key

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
