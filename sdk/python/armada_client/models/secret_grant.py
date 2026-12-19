from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.secret_delivery_mode_enum import SecretDeliveryModeEnum
from ..models.secret_grant_state_enum import SecretGrantStateEnum
from ..models.secret_grantee_kind_enum import SecretGranteeKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.containment_statement import ContainmentStatement
    from ..models.secret_grant_scope import SecretGrantScope


T = TypeVar("T", bound="SecretGrant")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "SecretId",
    "GranteeKind",
    "Scopes",
    "DeliveryMode",
    "Delegable",
    "State",
    "CreatedUtc",
    "SecretName",
    "EmployeeId",
    "ToolServerId",
    "WorkflowProfileId",
    "GranteeName",
    "VariableName",
    "FileName",
    "HarborId",
    "KeyReach",
    "ExpiresUtc",
    "GrantedByUserId",
    "GrantedByEmployeeId",
    "SourceGrantId",
    "Containment",
    "RevokedUtc",
    "RevokedByUserId",
    "RevokedByEmployeeId",
    "LastUsedUtc",
)


@_attrs_define
class SecretGrant:
    """
    Attributes:
        id (str):
        tenant_id (str):
        secret_id (str):
        grantee_kind (SecretGranteeKindEnum):
        scopes (list[SecretGrantScope]):
        delivery_mode (SecretDeliveryModeEnum):
        delegable (bool):
        state (SecretGrantStateEnum):
        created_utc (datetime.datetime):
        secret_name (None | str | Unset):
        employee_id (None | str | Unset):
        tool_server_id (None | str | Unset):
        workflow_profile_id (None | str | Unset):
        grantee_name (None | str | Unset):
        variable_name (None | str | Unset):
        file_name (None | str | Unset):
        harbor_id (None | str | Unset):
        key_reach (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
        granted_by_user_id (None | str | Unset):
        granted_by_employee_id (None | str | Unset):
        source_grant_id (None | str | Unset):
        containment (ContainmentStatement | None | Unset):
        revoked_utc (datetime.datetime | None | Unset):
        revoked_by_user_id (None | str | Unset):
        revoked_by_employee_id (None | str | Unset):
        last_used_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    secret_id: str
    grantee_kind: SecretGranteeKindEnum
    scopes: list[SecretGrantScope]
    delivery_mode: SecretDeliveryModeEnum
    delegable: bool
    state: SecretGrantStateEnum
    created_utc: datetime.datetime
    secret_name: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    tool_server_id: None | str | Unset = UNSET
    workflow_profile_id: None | str | Unset = UNSET
    grantee_name: None | str | Unset = UNSET
    variable_name: None | str | Unset = UNSET
    file_name: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    key_reach: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    granted_by_user_id: None | str | Unset = UNSET
    granted_by_employee_id: None | str | Unset = UNSET
    source_grant_id: None | str | Unset = UNSET
    containment: ContainmentStatement | None | Unset = UNSET
    revoked_utc: datetime.datetime | None | Unset = UNSET
    revoked_by_user_id: None | str | Unset = UNSET
    revoked_by_employee_id: None | str | Unset = UNSET
    last_used_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.containment_statement import ContainmentStatement  # noqa: PLC0415

        id = self.id

        tenant_id = self.tenant_id

        secret_id = self.secret_id

        grantee_kind = self.grantee_kind.value

        scopes = []
        for scopes_item_data in self.scopes:
            scopes_item = scopes_item_data.to_dict()
            scopes.append(scopes_item)

        delivery_mode = self.delivery_mode.value

        delegable = self.delegable

        state = self.state.value

        created_utc = utc_text(self.created_utc)

        secret_name: None | str | Unset
        if isinstance(self.secret_name, Unset):
            secret_name = UNSET
        else:
            secret_name = self.secret_name

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        tool_server_id: None | str | Unset
        if isinstance(self.tool_server_id, Unset):
            tool_server_id = UNSET
        else:
            tool_server_id = self.tool_server_id

        workflow_profile_id: None | str | Unset
        if isinstance(self.workflow_profile_id, Unset):
            workflow_profile_id = UNSET
        else:
            workflow_profile_id = self.workflow_profile_id

        grantee_name: None | str | Unset
        if isinstance(self.grantee_name, Unset):
            grantee_name = UNSET
        else:
            grantee_name = self.grantee_name

        variable_name: None | str | Unset
        if isinstance(self.variable_name, Unset):
            variable_name = UNSET
        else:
            variable_name = self.variable_name

        file_name: None | str | Unset
        if isinstance(self.file_name, Unset):
            file_name = UNSET
        else:
            file_name = self.file_name

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        key_reach: None | str | Unset
        if isinstance(self.key_reach, Unset):
            key_reach = UNSET
        else:
            key_reach = self.key_reach

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        granted_by_user_id: None | str | Unset
        if isinstance(self.granted_by_user_id, Unset):
            granted_by_user_id = UNSET
        else:
            granted_by_user_id = self.granted_by_user_id

        granted_by_employee_id: None | str | Unset
        if isinstance(self.granted_by_employee_id, Unset):
            granted_by_employee_id = UNSET
        else:
            granted_by_employee_id = self.granted_by_employee_id

        source_grant_id: None | str | Unset
        if isinstance(self.source_grant_id, Unset):
            source_grant_id = UNSET
        else:
            source_grant_id = self.source_grant_id

        containment: dict[str, Any] | None | Unset
        if isinstance(self.containment, Unset):
            containment = UNSET
        elif isinstance(self.containment, ContainmentStatement):
            containment = self.containment.to_dict()
        else:
            containment = self.containment

        revoked_utc: None | str | Unset
        if isinstance(self.revoked_utc, Unset):
            revoked_utc = UNSET
        elif isinstance(self.revoked_utc, datetime.datetime):
            revoked_utc = utc_text(self.revoked_utc)
        else:
            revoked_utc = self.revoked_utc

        revoked_by_user_id: None | str | Unset
        if isinstance(self.revoked_by_user_id, Unset):
            revoked_by_user_id = UNSET
        else:
            revoked_by_user_id = self.revoked_by_user_id

        revoked_by_employee_id: None | str | Unset
        if isinstance(self.revoked_by_employee_id, Unset):
            revoked_by_employee_id = UNSET
        else:
            revoked_by_employee_id = self.revoked_by_employee_id

        last_used_utc: None | str | Unset
        if isinstance(self.last_used_utc, Unset):
            last_used_utc = UNSET
        elif isinstance(self.last_used_utc, datetime.datetime):
            last_used_utc = utc_text(self.last_used_utc)
        else:
            last_used_utc = self.last_used_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "SecretId": secret_id,
                "GranteeKind": grantee_kind,
                "Scopes": scopes,
                "DeliveryMode": delivery_mode,
                "Delegable": delegable,
                "State": state,
                "CreatedUtc": created_utc,
            }
        )
        if secret_name is not UNSET:
            field_dict["SecretName"] = secret_name
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if tool_server_id is not UNSET:
            field_dict["ToolServerId"] = tool_server_id
        if workflow_profile_id is not UNSET:
            field_dict["WorkflowProfileId"] = workflow_profile_id
        if grantee_name is not UNSET:
            field_dict["GranteeName"] = grantee_name
        if variable_name is not UNSET:
            field_dict["VariableName"] = variable_name
        if file_name is not UNSET:
            field_dict["FileName"] = file_name
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if key_reach is not UNSET:
            field_dict["KeyReach"] = key_reach
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if granted_by_user_id is not UNSET:
            field_dict["GrantedByUserId"] = granted_by_user_id
        if granted_by_employee_id is not UNSET:
            field_dict["GrantedByEmployeeId"] = granted_by_employee_id
        if source_grant_id is not UNSET:
            field_dict["SourceGrantId"] = source_grant_id
        if containment is not UNSET:
            field_dict["Containment"] = containment
        if revoked_utc is not UNSET:
            field_dict["RevokedUtc"] = revoked_utc
        if revoked_by_user_id is not UNSET:
            field_dict["RevokedByUserId"] = revoked_by_user_id
        if revoked_by_employee_id is not UNSET:
            field_dict["RevokedByEmployeeId"] = revoked_by_employee_id
        if last_used_utc is not UNSET:
            field_dict["LastUsedUtc"] = last_used_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.containment_statement import ContainmentStatement  # noqa: PLC0415
        from ..models.secret_grant_scope import SecretGrantScope  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        secret_id = d.pop("SecretId")

        grantee_kind = SecretGranteeKindEnum(d.pop("GranteeKind"))

        scopes = []
        _scopes = d.pop("Scopes")
        for scopes_item_data in _scopes:
            scopes_item = SecretGrantScope.from_dict(scopes_item_data)

            scopes.append(scopes_item)

        delivery_mode = SecretDeliveryModeEnum(d.pop("DeliveryMode"))

        delegable = d.pop("Delegable")

        state = SecretGrantStateEnum(d.pop("State"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_secret_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        secret_name = _parse_secret_name(d.pop("SecretName", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_tool_server_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tool_server_id = _parse_tool_server_id(d.pop("ToolServerId", UNSET))

        def _parse_workflow_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workflow_profile_id = _parse_workflow_profile_id(d.pop("WorkflowProfileId", UNSET))

        def _parse_grantee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        grantee_name = _parse_grantee_name(d.pop("GranteeName", UNSET))

        def _parse_variable_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        variable_name = _parse_variable_name(d.pop("VariableName", UNSET))

        def _parse_file_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        file_name = _parse_file_name(d.pop("FileName", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_key_reach(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key_reach = _parse_key_reach(d.pop("KeyReach", UNSET))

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

        def _parse_granted_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        granted_by_user_id = _parse_granted_by_user_id(d.pop("GrantedByUserId", UNSET))

        def _parse_granted_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        granted_by_employee_id = _parse_granted_by_employee_id(d.pop("GrantedByEmployeeId", UNSET))

        def _parse_source_grant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_grant_id = _parse_source_grant_id(d.pop("SourceGrantId", UNSET))

        def _parse_containment(data: object) -> ContainmentStatement | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                containment_type_0 = ContainmentStatement.from_dict(data)

                return containment_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ContainmentStatement | None | Unset, data)

        containment = _parse_containment(d.pop("Containment", UNSET))

        def _parse_revoked_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                revoked_utc_type_0 = datetime.datetime.fromisoformat(data)

                return revoked_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        revoked_utc = _parse_revoked_utc(d.pop("RevokedUtc", UNSET))

        def _parse_revoked_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revoked_by_user_id = _parse_revoked_by_user_id(d.pop("RevokedByUserId", UNSET))

        def _parse_revoked_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revoked_by_employee_id = _parse_revoked_by_employee_id(d.pop("RevokedByEmployeeId", UNSET))

        def _parse_last_used_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_used_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_used_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_used_utc = _parse_last_used_utc(d.pop("LastUsedUtc", UNSET))

        secret_grant = cls(
            id=id,
            tenant_id=tenant_id,
            secret_id=secret_id,
            grantee_kind=grantee_kind,
            scopes=scopes,
            delivery_mode=delivery_mode,
            delegable=delegable,
            state=state,
            created_utc=created_utc,
            secret_name=secret_name,
            employee_id=employee_id,
            tool_server_id=tool_server_id,
            workflow_profile_id=workflow_profile_id,
            grantee_name=grantee_name,
            variable_name=variable_name,
            file_name=file_name,
            harbor_id=harbor_id,
            key_reach=key_reach,
            expires_utc=expires_utc,
            granted_by_user_id=granted_by_user_id,
            granted_by_employee_id=granted_by_employee_id,
            source_grant_id=source_grant_id,
            containment=containment,
            revoked_utc=revoked_utc,
            revoked_by_user_id=revoked_by_user_id,
            revoked_by_employee_id=revoked_by_employee_id,
            last_used_utc=last_used_utc,
        )

        secret_grant.additional_properties = d
        return secret_grant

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
