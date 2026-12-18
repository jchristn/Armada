from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="RetentionSettings")

_WIRE_NAMES = camel_names(
    "ConversationArchiveAfterDays",
    "ConversationDeleteAfterDays",
    "JobRetentionDays",
    "ImportBatchRetentionDays",
    "CliPermissionRequestRetentionDays",
    "AgentAuditRetentionDays",
)


@_attrs_define
class RetentionSettings:
    """
    Attributes:
        conversation_archive_after_days (int):
        conversation_delete_after_days (int):
        job_retention_days (int):
        import_batch_retention_days (int):
        cli_permission_request_retention_days (int):
        agent_audit_retention_days (int):
    """

    conversation_archive_after_days: int
    conversation_delete_after_days: int
    job_retention_days: int
    import_batch_retention_days: int
    cli_permission_request_retention_days: int
    agent_audit_retention_days: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        conversation_archive_after_days = self.conversation_archive_after_days

        conversation_delete_after_days = self.conversation_delete_after_days

        job_retention_days = self.job_retention_days

        import_batch_retention_days = self.import_batch_retention_days

        cli_permission_request_retention_days = self.cli_permission_request_retention_days

        agent_audit_retention_days = self.agent_audit_retention_days

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ConversationArchiveAfterDays": conversation_archive_after_days,
                "ConversationDeleteAfterDays": conversation_delete_after_days,
                "JobRetentionDays": job_retention_days,
                "ImportBatchRetentionDays": import_batch_retention_days,
                "CliPermissionRequestRetentionDays": cli_permission_request_retention_days,
                "AgentAuditRetentionDays": agent_audit_retention_days,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        conversation_archive_after_days = d.pop("ConversationArchiveAfterDays")

        conversation_delete_after_days = d.pop("ConversationDeleteAfterDays")

        job_retention_days = d.pop("JobRetentionDays")

        import_batch_retention_days = d.pop("ImportBatchRetentionDays")

        cli_permission_request_retention_days = d.pop("CliPermissionRequestRetentionDays")

        agent_audit_retention_days = d.pop("AgentAuditRetentionDays")

        retention_settings = cls(
            conversation_archive_after_days=conversation_archive_after_days,
            conversation_delete_after_days=conversation_delete_after_days,
            job_retention_days=job_retention_days,
            import_batch_retention_days=import_batch_retention_days,
            cli_permission_request_retention_days=cli_permission_request_retention_days,
            agent_audit_retention_days=agent_audit_retention_days,
        )

        retention_settings.additional_properties = d
        return retention_settings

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
